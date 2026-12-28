using Ccw.Sports.BoxingTrainer.Application.Features.Audio.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Audio.Queries;
using Ccw.Sports.BoxingTrainer.Domain.Audio;
using Ccw.Sports.BoxingTrainer.Domain.Generation;
using Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Execution;

namespace Ccw.Sports.BoxingTrainer.Application.Features.Audio.Services;

/// <summary>
/// The audio instruction scheduler. The workout engine hands it cues (lists of semantic fragments, optionally preceded by a bundled effect) and it plays them
/// through <see cref="IAudioPlayerPort"/> one cue at a time, so cues can never overlap whatever the
/// timing of the requests. Waiting cues are ordered by priority then arrival, a short gap separates consecutive cues,
/// and cues that waited longer than their maximum start delay are dropped instead of being spoken late. For each cue it
/// fetches from <see cref="IAudioManifestPort"/> the manifest of the voice chosen in <see cref="VoiceSelectionService"/> and that of the default voice (the first
/// available one, also used when the head provides no selection). A fragment is spoken by the chosen voice when it has the line in the tone asked for, otherwise by the
/// default voice; a cue with a line neither of them has is reported as unspeakable and nothing plays. When a line has several takes, one is picked at random for each
/// use, never the take played last. The gap asked between the fragments of a cue is an additional delay after each preceding fragment, and the next recording is
/// announced to the player while the one before it plays, so a short gap is not held up. Time
/// comes from <see cref="TimeProvider"/> so tests drive it with a virtual clock. Every recording that plays to its end is timed, and the typical extra
/// time the player takes (<see cref="PureClipDelay"/>) is part of every speech length estimate. State lives in the instance; register it
/// as a singleton so every caller shares one queue. Each Handle(<see cref="EnqueueAudioCueCommand"/>) task completes
/// when its cue has ended, and never throws for playback problems; they are reported in the <see cref="AudioCueResult"/>. When an idle cue starts synchronously,
/// <see cref="EnqueueAudioCueCommand.StartCondition"/> and <see cref="EnqueueAudioCueCommand.FragmentStarted"/> may run inline on the caller's Handle stack.
/// </summary>
public sealed class AudioInstructionService
{
    private readonly IAudioPlayerPort player;
    private readonly IAudioManifestPort manifests;
    private readonly TimeProvider timeProvider;
    private readonly VoiceSelectionService? voices;
    private readonly CombinationCueSelectionService? effects;

    /// <summary>Creates a scheduler using the default effect when no effect preference is provided.</summary>
    public AudioInstructionService(IAudioPlayerPort player, IAudioManifestPort manifests, TimeProvider timeProvider, VoiceSelectionService? voices = null)
        : this(player, manifests, timeProvider, voices, null)
    {
    }

    /// <summary>Creates a scheduler using the stored effect preference.</summary>
    public AudioInstructionService(IAudioPlayerPort player, IAudioManifestPort manifests, TimeProvider timeProvider,
        VoiceSelectionService? voices, CombinationCueSelectionService? effects)
    {
        this.player = player;
        this.manifests = manifests;
        this.timeProvider = timeProvider;
        this.voices = voices;
        this.effects = effects;
        _takes = new GenerationRandom(unchecked((int)timeProvider.GetUtcNow().Ticks));
    }

    private static readonly TimeSpan CueGap = TimeSpan.FromMilliseconds(150);

    private readonly object _gate = new();
    private readonly object _previewGate = new();
    private CancellationTokenSource? _externalPreview;

    // Both preview services share this lease, including the silent wait between the sample's two calls.
    internal CancellationTokenSource BeginExternalPreview(CancellationToken cancellationToken)
    {
        lock (_previewGate)
        {
            _externalPreview?.Cancel();
            return _externalPreview = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        }
    }

    internal void EndExternalPreview(CancellationTokenSource preview)
    {
        lock (_previewGate)
        {
            if (ReferenceEquals(_externalPreview, preview))
            {
                _externalPreview = null;
            }
            preview.Dispose();
        }
    }

    private void CancelExternalPreview()
    {
        lock (_previewGate)
        {
            _externalPreview?.Cancel();
        }
    }

    private readonly List<PendingCue> _queue = [];
    private readonly Queue<TimeSpan> _clipDelays = new(PureClipDelay.Window);
    private PendingCue? _current;
    private bool _draining;
    private long? _lastCueEndTimestamp;
    private readonly Dictionary<(string Voice, AudioFragmentKey Line, VoiceTone? Tone), int?> _lastTakes = [];
    private readonly GenerationRandom _takes;

    /// <summary>Queues a cue and completes when it has been spoken, dropped, cancelled or has failed.</summary>
    public Task<AudioCueResult> Handle(EnqueueAudioCueCommand command, CancellationToken cancellationToken) =>
        Enqueue(command, command?.PlayCombinationChangeEffect == true ? effects?.Selected ?? AudioEffectCue.CombinationChange : null, cancellationToken);

    /// <summary>The duration currently reserved for a changed-combination cue.</summary>
    public TimeSpan CombinationEffectDuration => PureAudioEffect.Duration(effects?.Selected ?? AudioEffectCue.CombinationChange);

    /// <summary>Plays an effect through the shared queue without changing the saved selection.</summary>
    public Task<AudioCueResult> Handle(EnqueueAudioEffectCommand command, CancellationToken cancellationToken) =>
        Enqueue(new EnqueueAudioCueCommand([], StartCondition: (command ?? throw new ArgumentNullException(nameof(command))).StartCondition), command.Effect, cancellationToken);

    private Task<AudioCueResult> Enqueue(EnqueueAudioCueCommand command, AudioEffectCue? effect, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentNullException.ThrowIfNull(command.Fragments);
        if ((command.Fragments.Count == 0 && effect is null) || command.Fragments.Any(f => f is null))
        {
            throw new ArgumentException("A cue needs at least one fragment and no null fragments.", nameof(command));
        }

        if (!Enum.IsDefined(command.Priority))
        {
            throw new ArgumentException($"Undefined priority '{command.Priority}'.", nameof(command));
        }

        if (command.MaxStartDelay is { } delay && delay < TimeSpan.Zero)
        {
            throw new ArgumentException("MaxStartDelay must not be negative.", nameof(command));
        }

        if (command.FragmentGap < TimeSpan.Zero)
        {
            throw new ArgumentException("FragmentGap must not be negative.", nameof(command));
        }

        if (!(command.SpeechSpeed > 0) || double.IsInfinity(command.SpeechSpeed))
        {
            throw new ArgumentException("SpeechSpeed must be a positive number.", nameof(command));
        }

        if (cancellationToken.IsCancellationRequested)
        {
            return Task.FromResult(AudioCueResult.Of(AudioCueOutcome.Cancelled));
        }

        var cue = new PendingCue(command, effect, timeProvider.GetTimestamp());
        cue.CancellationRegistration = cancellationToken.Register(() => OnCallerCancelled(cue));
        var startDrain = false;
        lock (_gate)
        {
            _queue.Add(cue);
            if (!_draining)
            {
                _draining = true;
                startDrain = true;
            }
        }

        if (startDrain)
        {
            _ = DrainAsync();
        }

        return cue.Completion.Task;
    }

    /// <summary>
    /// How long the fragments take to speak on this device with the chosen voice (their recorded lengths, the longest wording where none is chosen yet, the delay the
    /// player typically adds to each, and the gaps between them), or null when no voice can speak one of them.
    /// </summary>
    public async Task<TimeSpan?> Handle(EstimateCueQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        ArgumentNullException.ThrowIfNull(query.Fragments);
        var voice = await VoiceAsync(cancellationToken);
        var delay = TypicalClipDelay();
        var total = TimeSpan.Zero;
        for (var position = 0; position < query.Fragments.Count; position++)
        {
            var fragment = query.Fragments[position];
            if (voice.Speaking(fragment) is not { } manifest || !manifest.TryGetTiming(fragment, out var timing))
            {
                return null;
            }

            total += DurationAtSpeed(timing, query.SpeechSpeed) + delay;
            if (position > 0)
            {
                total += query.FragmentGap;
            }
        }

        return total;
    }

    /// <summary>Returns the duration of a recording at the selected speech speed, rounded up so an estimate is never short.</summary>
    private static TimeSpan DurationAtSpeed(AudioFragmentTiming timing, double speed) =>
        TimeSpan.FromMilliseconds(Math.Ceiling(timing.Duration.TotalMilliseconds / speed));

    /// <summary>The fragments, each with the wording to speak next; a fragment no voice can speak is left as it is.</summary>
    public async Task<IReadOnlyList<AudioFragmentKey>> Handle(ChooseTakesQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        ArgumentNullException.ThrowIfNull(query.Fragments);
        var voice = await VoiceAsync(cancellationToken);
        return [.. query.Fragments.Select(f => voice.Speaking(f) is { } manifest ? ChooseTake(manifest, f) : f)];
    }

    /// <summary>
    /// A take chosen ahead of its cue may have been played in the meantime. It is then swapped for another one that is no longer, so a length checked for the cue
    /// still holds; when every other take is longer it is kept.
    /// </summary>
    private AudioFragmentKey NotARepeat(AudioManifest manifest, AudioFragmentKey fragment)
    {
        var takes = manifest.Takes(fragment);
        lock (_gate)
        {
            if (takes.Count < 2 || !_lastTakes.TryGetValue((manifest.VoiceId, fragment.Line, takes[0].Tone), out var last) || last != fragment.Take
                || !manifest.TryGetTiming(fragment, out var chosen))
            {
                return fragment;
            }

            var others = takes.Where(k => k.Take != last && manifest.TryGetTiming(k, out var timing) && timing.Duration <= chosen.Duration).ToArray();
            return others.Length == 0 ? fragment : fragment.WithTake(others[_takes.NextInt(others.Length)].Take);
        }
    }

    private async Task<Voice> VoiceAsync(CancellationToken cancellationToken)
    {
        var chosen = await manifests.GetManifestAsync(voices?.SelectedVoiceId, cancellationToken);
        var fallback = await manifests.GetManifestAsync(null, cancellationToken);
        return new Voice(chosen, fallback);
    }

    private AudioFragmentKey ChooseTake(AudioManifest manifest, AudioFragmentKey fragment)
    {
        var takes = manifest.Takes(fragment);
        if (fragment.Take is not null || takes.Count == 0)
        {
            return fragment;
        }

        lock (_gate)
        {
            if (takes.Count > 1 && _lastTakes.TryGetValue((manifest.VoiceId, fragment.Line, takes[0].Tone), out var last))
            {
                takes = [.. takes.Where(k => k.Take != last)];
            }

            return fragment.WithTake(takes[_takes.NextInt(takes.Count)].Take);
        }
    }

    /// <summary>Discards the waiting cues and, if asked, stops the one being spoken. Waiting cues complete as cancelled.</summary>
    public void Handle(CancelPendingAudioCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        if (command.StopCurrent)
        {
            CancelExternalPreview();
        }
        List<PendingCue> discarded;
        PendingCue? current;
        lock (_gate)
        {
            discarded = [.. _queue];
            _queue.Clear();
            current = command.StopCurrent ? _current : null;
        }

        foreach (var cue in discarded)
        {
            cue.Complete(AudioCueResult.Of(AudioCueOutcome.Cancelled));
        }

        current?.StopPlayback();
    }

    private TimeSpan TypicalClipDelay()
    {
        lock (_gate)
        {
            return PureClipDelay.Typical(_clipDelays);
        }
    }

    private void MeasureClipDelay(AudioManifest manifest, AudioFragmentKey fragment, double speed, TimeSpan taken)
    {
        if (!manifest.TryGetTiming(fragment, out var timing))
        {
            return;
        }

        lock (_gate)
        {
            if (_clipDelays.Count == PureClipDelay.Window)
            {
                _clipDelays.Dequeue();
            }

            _clipDelays.Enqueue(PureClipDelay.Sample(taken, timing.Duration / speed));
        }
    }

    private void OnCallerCancelled(PendingCue cue)
    {
        bool wasQueued;
        lock (_gate)
        {
            wasQueued = _queue.Remove(cue);
        }

        if (wasQueued)
        {
            cue.Complete(AudioCueResult.Of(AudioCueOutcome.Cancelled));
        }
        else
        {
            cue.StopPlayback();
        }
    }

    private async Task DrainAsync()
    {
        try
        {
            while (true)
            {
                lock (_gate)
                {
                    if (_queue.Count == 0)
                    {
                        _draining = false;
                        return;
                    }
                }

                await WaitForCueGapAsync();

                PendingCue? cue;
                lock (_gate)
                {
                    cue = TakeNext();
                    if (cue is null)
                    {
                        _draining = false;
                        return;
                    }

                    _current = cue;
                }

                try
                {
                    cue.Complete(await PlayCueAsync(cue));
                }
                finally
                {
                    lock (_gate)
                    {
                        _current = null;
                    }
                }
            }
        }
        finally
        {
            // Normal exits already cleared the flag; this keeps an unexpected exception from leaving the queue without a drain loop for good.
            lock (_gate)
            {
                _draining = false;
            }
        }
    }

    private async Task WaitForCueGapAsync()
    {
        if (_lastCueEndTimestamp is not { } last)
        {
            return;
        }

        var remaining = CueGap - timeProvider.GetElapsedTime(last);
        if (remaining > TimeSpan.Zero)
        {
            await Task.Delay(remaining, timeProvider);
        }
    }

    private PendingCue? TakeNext()
    {
        PendingCue? best = null;
        foreach (var cue in _queue)
        {
            if (best is null || cue.Command.Priority > best.Command.Priority)
            {
                best = cue;
            }
        }

        if (best is not null)
        {
            _queue.Remove(best);
        }

        return best;
    }

    private bool IsStale(PendingCue cue) =>
        cue.Command.MaxStartDelay is { } max && timeProvider.GetElapsedTime(cue.EnqueuedTimestamp) > max;

    private async Task<AudioCueResult> PlayCueAsync(PendingCue cue)
    {
        var playbackStarted = false;
        var prepared = false;
        try
        {
            // A stop request wins over staleness whenever it arrived first, so each check below looks at cancellation before the deadline.
            if (cue.PlaybackToken.IsCancellationRequested)
            {
                return AudioCueResult.Of(AudioCueOutcome.Cancelled);
            }

            if (IsStale(cue))
            {
                return AudioCueResult.Of(AudioCueOutcome.Dropped);
            }

            if (cue.Command.Fragments.Count == 0 && cue.Effect is { } previewEffect)
            {
                if (cue.Command.StartCondition is { } previewCondition && !previewCondition())
                {
                    return AudioCueResult.Of(AudioCueOutcome.Dropped);
                }
                playbackStarted = true;
                await player.PlayEffectAsync(previewEffect, cue.PlaybackToken);
                return AudioCueResult.Of(AudioCueOutcome.Played);
            }

            var voice = await VoiceAsync(cue.PlaybackToken);
            if (cue.PlaybackToken.IsCancellationRequested)
            {
                return AudioCueResult.Of(AudioCueOutcome.Cancelled);
            }

            var missing = cue.Command.Fragments.Where(f => voice.Speaking(f) is null).Distinct().ToArray();
            if (missing.Length > 0)
            {
                return new AudioCueResult(AudioCueOutcome.Unspeakable, missing);
            }

            // The manifest lookup counts towards the start delay: a cue that went stale while it was loading must not start speaking.
            if (IsStale(cue))
            {
                return AudioCueResult.Of(AudioCueOutcome.Dropped);
            }

            // Asked last, so it sees everything that happened while the cue waited its turn.
            if (cue.Command.StartCondition is { } condition && !condition())
            {
                return AudioCueResult.Of(AudioCueOutcome.Dropped);
            }

            var next = Resolve(voice, cue.Command.Fragments[0]);
            if (cue.Effect is { } effect)
            {
                prepared = true;
                player.Prepare(next.Manifest, next.Fragment);
                playbackStarted = true;
                try
                {
                    await player.PlayEffectAsync(effect, cue.PlaybackToken);
                }
                catch (OperationCanceledException) when (cue.PlaybackToken.IsCancellationRequested)
                {
                    return AudioCueResult.Of(AudioCueOutcome.Cancelled);
                }
                catch (Exception ex) when (ex is not AudioInterruptedException)
                {
                    // A missing optional effect must not suppress the spoken workout instruction that follows it.
                }
            }

            for (var position = 0; position < cue.Command.Fragments.Count; position++)
            {
                var (manifest, fragment, timing) = next;
                if (position > 0 && cue.Command.FragmentGap is var wait && wait > TimeSpan.Zero)
                {
                    await Task.Delay(wait, timeProvider, cue.PlaybackToken);
                }

                cue.PlaybackToken.ThrowIfCancellationRequested();
                playbackStarted = true;
                cue.Command.FragmentStarted?.Invoke(position);
                lock (_gate)
                {
                    _lastTakes[(manifest.VoiceId, fragment.Line, fragment.Tone)] = fragment.Take;
                }

                var started = timeProvider.GetTimestamp();
                var playing = player.PlayAsync(manifest, fragment, cue.Command.SpeechSpeed, cue.PlaybackToken);

                // Chosen after the current take is on record, so a repeated line is not given the same wording twice.
                if (position + 1 < cue.Command.Fragments.Count && !playing.IsFaulted)
                {
                    next = Resolve(voice, cue.Command.Fragments[position + 1]);
                    prepared = true;
                    player.Prepare(next.Manifest, next.Fragment);
                }

                await playing;

                // Reached only when the recording played to its end: a cut-off, interrupted or failed one says nothing about the delay.
                MeasureClipDelay(manifest, fragment, cue.Command.SpeechSpeed, timeProvider.GetElapsedTime(started));
            }

            return AudioCueResult.Of(AudioCueOutcome.Played);
        }
        catch (OperationCanceledException) when (cue.PlaybackToken.IsCancellationRequested)
        {
            return AudioCueResult.Of(AudioCueOutcome.Cancelled);
        }
        catch (Exception ex)
        {
            return new AudioCueResult(AudioCueOutcome.Failed, [], ex.Message);
        }
        finally
        {
            // A cue that was cancelled or failed between two fragments leaves the announced one unplayed.
            if (prepared)
            {
                player.DiscardPrepared();
            }

            // Only speech starts a cue gap; a cue that was dropped, unspeakable or cancelled before any fragment played leaves no silence to protect.
            if (playbackStarted)
            {
                _lastCueEndTimestamp = timeProvider.GetTimestamp();
            }
        }
    }

    /// <summary>The recording to play for a fragment of a cue; every fragment was checked, so a voice has it, in the tone asked for or the nearest one.</summary>
    private (AudioManifest Manifest, AudioFragmentKey Fragment, AudioFragmentTiming Timing) Resolve(Voice voice, AudioFragmentKey asked)
    {
        var manifest = voice.Speaking(asked)!;
        manifest.TryResolve(NotARepeat(manifest, ChooseTake(manifest, asked)), out var fragment);
        manifest.TryGetTiming(fragment, out var timing);
        return (manifest, fragment, timing);
    }

    /// <summary>The chosen voice and the default one that stands in for what it lacks.</summary>
    private sealed record Voice(AudioManifest Chosen, AudioManifest Fallback)
    {
        public AudioManifest? Speaking(AudioFragmentKey key) =>
            Chosen.HasTone(key) ? Chosen
            : Fallback.HasTone(key) ? Fallback
            : Fallback.Contains(key) ? Fallback
            : Chosen.Contains(key) ? Chosen
            : null;
    }

    private sealed class PendingCue
    {
        // Deliberately never disposed: a plain source (no timer, no linked registration) holds no resources to release, and
        // disposing it could race with a concurrent Cancel from a stop request. Its token doubles as the cue's "stop requested" flag.
        private readonly CancellationTokenSource _playback = new();

        public PendingCue(EnqueueAudioCueCommand command, AudioEffectCue? effect, long enqueuedTimestamp)
        {
            Command = command;
            Effect = effect;
            EnqueuedTimestamp = enqueuedTimestamp;
        }

        public EnqueueAudioCueCommand Command { get; }

        public AudioEffectCue? Effect { get; }

        public long EnqueuedTimestamp { get; }

        public CancellationToken PlaybackToken => _playback.Token;

        public CancellationTokenRegistration CancellationRegistration { get; set; }

        public TaskCompletionSource<AudioCueResult> Completion { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public void StopPlayback() => _playback.Cancel();

        public void Complete(AudioCueResult result)
        {
            CancellationRegistration.Dispose();
            Completion.TrySetResult(result);
        }
    }
}
