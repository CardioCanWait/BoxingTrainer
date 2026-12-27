using Ccw.Sports.BoxingTrainer.Domain.Audio;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;
using Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Support;

/// <summary>
/// Hardware-free <see cref="IAudioPlayerPort"/> for deterministic tests. "Playing" a fragment waits for its manifest
/// duration (plus <see cref="ExtraTime"/>) on a <see cref="VirtualAudioClock"/>, records when it started and whether it finished or was cancelled, and
/// flags any moment at which two fragments play at once, which is what the scheduler must never allow. Fragments missing
/// from the manifest, or requests for another voice pack than the manifest's, fail like a real player that cannot find a recording.
/// </summary>
public sealed class MockAudioPlayer(AudioManifest manifest, VirtualAudioClock clock) : IAudioPlayerPort
{
    private readonly object _playsLock = new();
    private readonly List<PlayedFragment> _plays = [];
    private readonly List<PlayedEffect> _effects = [];
    private readonly List<(AudioFragmentKey Key, TimeSpan At)> _prepared = [];
    private int _active;

    /// <summary>Every fragment the player was asked to play, in call order.</summary>
    public IReadOnlyList<PlayedFragment> Plays
    {
        get
        {
            lock (_playsLock)
            {
                return _plays.ToArray();
            }
        }
    }

    /// <summary>Every app-owned effect the player was asked to play, in call order.</summary>
    public IReadOnlyList<PlayedEffect> Effects
    {
        get
        {
            lock (_playsLock)
            {
                return _effects.ToArray();
            }
        }
    }

    /// <summary>True once two fragments were playing at the same time.</summary>
    public bool OverlapDetected { get; private set; }

    /// <summary>Time every fragment takes beyond its recorded length, like the start and release of a real player; none unless set.</summary>
    public TimeSpan ExtraTime { get; set; }

    /// <summary>Optional failure returned by an effect playback request.</summary>
    public Exception? EffectFailure { get; set; }

    /// <summary>Virtual playback length for optional effects; defaults to zero so unrelated workout timing tests stay focused.</summary>
    public TimeSpan EffectDuration { get; set; }

    /// <summary>Number of fragments playing right now.</summary>
    public int ActivePlays => _active;

    /// <summary>Every fragment announced ahead of its play, with the virtual time of the announcement.</summary>
    public IReadOnlyList<(AudioFragmentKey Key, TimeSpan At)> Prepared => _prepared;

    /// <inheritdoc />
    public void Prepare(AudioManifest selectedManifest, AudioFragmentKey key)
    {
        _prepared.Add((key, clock.Elapsed));
        Waiting = key;
    }

    /// <summary>The announced fragment the player still holds ready: neither played nor discarded.</summary>
    public AudioFragmentKey? Waiting { get; private set; }

    /// <inheritdoc />
    public void DiscardPrepared() => Waiting = null;

    /// <inheritdoc />
    public async Task PlayAsync(AudioManifest selectedManifest, AudioFragmentKey key, double speed, CancellationToken cancellationToken)
    {
        if (selectedManifest.VoiceId != manifest.VoiceId)
        {
            throw new InvalidOperationException($"Mock player has voice pack '{manifest.VoiceId}', not '{selectedManifest.VoiceId}'.");
        }

        if (!manifest.TryGetTiming(key, out var timing))
        {
            throw new InvalidOperationException($"Mock voice pack has no fragment '{key}'.");
        }

        if (Waiting == key)
        {
            Waiting = null;
        }

        var play = new PlayedFragment(selectedManifest.VoiceId, key, clock.Elapsed, speed);
        lock (_playsLock)
        {
            _plays.Add(play);
        }

        if (++_active > 1)
        {
            OverlapDetected = true;
        }

        try
        {
            await Task.Delay((timing.Duration / speed) + ExtraTime, clock, cancellationToken);
            play.End = clock.Elapsed;
        }
        catch (OperationCanceledException)
        {
            play.Cancelled = true;
            throw;
        }
        finally
        {
            _active--;
        }
    }

    /// <inheritdoc />
    public async Task PlayEffectAsync(AudioEffectCue cue, CancellationToken cancellationToken)
    {
        var play = new PlayedEffect(cue, clock.Elapsed);
        lock (_playsLock)
        {
            _effects.Add(play);
        }

        if (EffectFailure is { } failure)
        {
            throw failure;
        }

        if (++_active > 1)
        {
            OverlapDetected = true;
        }

        try
        {
            await Task.Delay(EffectDuration + ExtraTime, clock, cancellationToken);
            play.End = clock.Elapsed;
        }
        catch (OperationCanceledException)
        {
            play.Cancelled = true;
            throw;
        }
        finally
        {
            _active--;
        }
    }

    /// <summary>Record of one play request.</summary>
    public sealed class PlayedFragment(string voiceId, AudioFragmentKey key, TimeSpan start, double speed)
    {
        /// <summary>How much faster than recorded the fragment was asked to play.</summary>
        public double Speed { get; } = speed;

        /// <summary>Voice pack the fragment was requested from.</summary>
        public string VoiceId { get; } = voiceId;

        /// <summary>Fragment requested.</summary>
        public AudioFragmentKey Key { get; } = key;

        /// <summary>Virtual time at which playback started.</summary>
        public TimeSpan Start { get; } = start;

        /// <summary>Virtual time at which playback finished; null while playing or when cancelled.</summary>
        public TimeSpan? End { get; internal set; }

        /// <summary>True when playback was stopped by cancellation.</summary>
        public bool Cancelled { get; internal set; }
    }

    /// <summary>Record of one app-owned effect playback.</summary>
    public sealed class PlayedEffect(AudioEffectCue cue, TimeSpan start)
    {
        /// <summary>The effect requested.</summary>
        public AudioEffectCue Cue { get; } = cue;

        /// <summary>Virtual time at which playback started.</summary>
        public TimeSpan Start { get; } = start;

        /// <summary>Virtual time at which playback finished, or null when it failed or was cancelled.</summary>
        public TimeSpan? End { get; internal set; }

        /// <summary>True when playback was stopped by cancellation.</summary>
        public bool Cancelled { get; internal set; }
    }
}
