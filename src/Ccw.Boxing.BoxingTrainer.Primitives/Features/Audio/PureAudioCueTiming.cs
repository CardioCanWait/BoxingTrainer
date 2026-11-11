using Ccw.Boxing.BoxingTrainer.Domain.Audio;

namespace Ccw.Boxing.BoxingTrainer.Primitives.Features.Audio;

/// <summary>
/// Deterministic cue measurement: lays the fragments of a cue end to end using the durations in an
/// <see cref="AudioManifest"/>. Reports the fragments the manifest lacks instead of guessing a duration, so a caller can
/// skip or substitute a cue that its voice pack cannot speak.
/// </summary>
public static class PureAudioCueTiming
{
    /// <summary>
    /// Measures a cue. Returns true with the timeline when every fragment is in the manifest; otherwise false with
    /// <paramref name="missing"/> listing the absent keys (distinct, first-seen order).
    /// </summary>
    public static bool TryMeasure(IReadOnlyList<AudioFragmentKey> fragments, AudioManifest manifest, out AudioCueTiming timing, out IReadOnlyList<AudioFragmentKey> missing)
    {
        ArgumentNullException.ThrowIfNull(fragments);
        ArgumentNullException.ThrowIfNull(manifest);
        if (fragments.Count == 0)
        {
            throw new ArgumentException("A cue needs at least one fragment.", nameof(fragments));
        }

        missing = manifest.FindMissing(fragments);
        if (missing.Count > 0)
        {
            timing = null!;
            return false;
        }

        var placements = new List<AudioFragmentPlacement>(fragments.Count);
        var offset = TimeSpan.Zero;
        foreach (var key in fragments)
        {
            manifest.TryGetTiming(key, out var fragmentTiming);
            placements.Add(new AudioFragmentPlacement(key, offset, fragmentTiming));
            offset += fragmentTiming.Duration;
        }

        timing = new AudioCueTiming(placements);
        return true;
    }
}
