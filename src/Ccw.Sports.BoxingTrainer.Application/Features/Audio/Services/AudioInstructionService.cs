using Ccw.Sports.BoxingTrainer.Application.Features.Audio.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Audio.Queries;
using Ccw.Sports.BoxingTrainer.Domain.Audio;
using Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;

namespace Ccw.Sports.BoxingTrainer.Application.Features.Audio.Services;

/// <summary>
/// The audio instruction scheduler. The workout engine hands it cues (lists of semantic fragments) and it speaks them
/// through <see cref="IAudioPlayerPort"/> strictly one fragment at a time, so cues can never overlap whatever the
/// timing of the requests. Waiting cues are ordered by priority then arrival, a short gap separates consecutive cues,
/// and cues that waited longer than their maximum start delay are dropped instead of being spoken late. For each cue it
/// fetches the manifest of the voice chosen in <see cref="VoiceSelectionService"/> (the first available one when the head provides no selection) from <see cref="IAudioManifestPort"/>, checks the voice pack can speak every fragment
/// (otherwise the cue is reported as unspeakable and nothing plays) and plays all fragments from that one pack. Time
/// comes from <see cref="TimeProvider"/> so tests drive it with a virtual clock. Every recording that plays to its end is timed, and the typical extra
/// time the player takes (<see cref="PureClipDelay"/>) is part of every speech length estimate. State lives in the instance; register it
/// as a singleton so every caller shares one queue. Each Handle(<see cref="EnqueueAudioCueCommand"/>) task completes
/// when its cue has ended, and never throws for playback problems; they are reported in the <see cref="AudioCueResult"/>. When an idle cue starts synchronously,
/// <see cref="EnqueueAudioCueCommand.StartCondition"/> and <see cref="EnqueueAudioCueCommand.FragmentStarted"/> may run inline on the caller's Handle stack.
/// </summary>
public sealed class AudioInstructionService(IAudioPlayerPort player, IAudioManifestPort manifests, TimeProvider timeProvider, VoiceSelectionService? voices = null)
{
    private static readonly TimeSpan CueGap = TimeSpan.FromMilliseconds(150);

    private readonly object _gate = new();
    private readonly List<PendingCue> _queue = [];
    private readonly Queue<TimeSpan> _clipDelays = new(PureClipDelay.Window);
    private PendingCue? _current;
    private bool _draining;
    private long? _lastCueEndTimestamp;

    /// <summary>Queues a cue and completes when it has been spoken, dropped, cancelled or has failed.</summary>
    public Task<AudioCueResult> Handle(EnqueueAudioCueCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentNullException.ThrowIfNull(command.Fragments);
        if (command.Fragments.Count == 0 || command.Fragments.Any(f => f is null))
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

        if (cancellationToken.IsCancellationRequested)
        {
            return Task.FromResult(AudioCueResult.Of(AudioCueOutcome.Cancelled));
        }

        var cue = new PendingCue(command, timeProvider.GetTimestamp());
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
    /// How long the fragments take to speak on this device with the active voice pack (their recorded lengths, the delay the player typically adds to each,
    /// and the gaps between them), or null when the pack lacks one of them.
    /// </summary>
    public async Task<TimeSpan?> Handle(EstimateCueQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        ArgumentNullException.ThrowIfNull(query.Fragments);
        var manifest = await manifests.GetManifestAsync(voices?.SelectedVoiceId, cancellationToken);
        var delay = TypicalClipDelay();
        var total = query.FragmentGap * Math.Max(0, query.Fragments.Count - 1);
        foreach (var fragment in query.Fragments)
        {
            if (!manifest.TryGetTiming(fragment, out var timing))
            {
                return null;
            }

            total += timing.Duration + delay;
        }

        return total;
    }

    /// <summary>Discards the waiting cues and, if asked, stops the one being spoken. Waiting cues complete as cancelled.</summary>
    public void Handle(CancelPendingAudioCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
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

    private void MeasureClipDelay(AudioManifest manifest, AudioFragmentKey fragment, TimeSpan taken)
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

            _clipDelays.Enqueue(PureClipDelay.Sample(taken, timing.Duration));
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

            var manifest = await manifests.GetManifestAsync(voices?.SelectedVoiceId, cue.PlaybackToken);
            if (cue.PlaybackToken.IsCancellationRequested)
            {
                return AudioCueResult.Of(AudioCueOutcome.Cancelled);
            }

            var missing = manifest.FindMissing(cue.Command.Fragments);
            if (missing.Count > 0)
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

            for (var position = 0; position < cue.Command.Fragments.Count; position++)
            {
                if (playbackStarted && cue.Command.FragmentGap > TimeSpan.Zero)
                {
                    await Task.Delay(cue.Command.FragmentGap, timeProvider, cue.PlaybackToken);
                }

                cue.PlaybackToken.ThrowIfCancellationRequested();
                playbackStarted = true;
                cue.Command.FragmentStarted?.Invoke(position);
                // Every fragment was checked above, so the pack has a recording of it, in the tone asked for or the nearest one.
                manifest.TryResolve(cue.Command.Fragments[position], out var fragment);
                var started = timeProvider.GetTimestamp();
                await player.PlayAsync(manifest, fragment, cue.PlaybackToken);

                // Reached only when the recording played to its end: a cut-off, interrupted or failed one says nothing about the delay.
                MeasureClipDelay(manifest, fragment, timeProvider.GetElapsedTime(started));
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
            // Only speech starts a cue gap; a cue that was dropped, unspeakable or cancelled before any fragment played leaves no silence to protect.
            if (playbackStarted)
            {
                _lastCueEndTimestamp = timeProvider.GetTimestamp();
            }
        }
    }

    private sealed class PendingCue
    {
        // Deliberately never disposed: a plain source (no timer, no linked registration) holds no resources to release, and
        // disposing it could race with a concurrent Cancel from a stop request. Its token doubles as the cue's "stop requested" flag.
        private readonly CancellationTokenSource _playback = new();

        public PendingCue(EnqueueAudioCueCommand command, long enqueuedTimestamp)
        {
            Command = command;
            EnqueuedTimestamp = enqueuedTimestamp;
        }

        public EnqueueAudioCueCommand Command { get; }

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
