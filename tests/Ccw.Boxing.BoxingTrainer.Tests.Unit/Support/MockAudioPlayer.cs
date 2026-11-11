using Ccw.Boxing.BoxingTrainer.Domain.Audio;
using Ccw.Boxing.BoxingTrainer.Ports.Contracts.Driven;

namespace Ccw.Boxing.BoxingTrainer.Tests.Unit.Support;

/// <summary>
/// Hardware-free <see cref="IAudioPlayerPort"/> for deterministic tests. "Playing" a fragment waits for its manifest
/// duration on a <see cref="VirtualAudioClock"/>, records when it started and whether it finished or was cancelled, and
/// flags any moment at which two fragments play at once, which is what the scheduler must never allow. Fragments missing
/// from the manifest fail like a real player that cannot find a recording.
/// </summary>
public sealed class MockAudioPlayer(AudioManifest manifest, VirtualAudioClock clock) : IAudioPlayerPort
{
    private readonly List<PlayedFragment> _plays = [];
    private int _active;

    /// <summary>Every fragment the player was asked to play, in call order.</summary>
    public IReadOnlyList<PlayedFragment> Plays => _plays;

    /// <summary>True once two fragments were playing at the same time.</summary>
    public bool OverlapDetected { get; private set; }

    /// <summary>Number of fragments playing right now.</summary>
    public int ActivePlays => _active;

    /// <inheritdoc />
    public async Task PlayAsync(AudioFragmentKey key, CancellationToken cancellationToken)
    {
        if (!manifest.TryGetTiming(key, out var timing))
        {
            throw new InvalidOperationException($"Mock voice pack has no fragment '{key}'.");
        }

        var play = new PlayedFragment(key, clock.Elapsed);
        _plays.Add(play);
        if (++_active > 1)
        {
            OverlapDetected = true;
        }

        try
        {
            await Task.Delay(timing.Duration, clock, cancellationToken);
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
    public sealed class PlayedFragment(AudioFragmentKey key, TimeSpan start)
    {
        /// <summary>Fragment requested.</summary>
        public AudioFragmentKey Key { get; } = key;

        /// <summary>Virtual time at which playback started.</summary>
        public TimeSpan Start { get; } = start;

        /// <summary>Virtual time at which playback finished; null while playing or when cancelled.</summary>
        public TimeSpan? End { get; internal set; }

        /// <summary>True when playback was stopped by cancellation.</summary>
        public bool Cancelled { get; internal set; }
    }
}
