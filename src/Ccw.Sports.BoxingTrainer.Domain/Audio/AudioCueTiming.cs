namespace Ccw.Sports.BoxingTrainer.Domain.Audio;

/// <summary>
/// Measured timeline of a cue, which is an ordered list of fragments spoken back to back as one spoken command such as
/// "Jab, cross, hook". Fragments are concatenated in order with no extra gap; each placement's offset is the sum of the
/// durations before it. Callers use <see cref="TotalDuration"/> to check a cue fits its interval, and
/// <see cref="SpeechStart"/>/<see cref="SpeechEnd"/> to align speech with other sounds ignoring recorded padding.
/// </summary>
public sealed class AudioCueTiming
{
    /// <summary>Creates the timing from placements already in playback order.</summary>
    public AudioCueTiming(IReadOnlyList<AudioFragmentPlacement> placements)
    {
        ArgumentNullException.ThrowIfNull(placements);
        if (placements.Count == 0)
        {
            throw new ArgumentException("A cue needs at least one fragment.", nameof(placements));
        }

        if (placements.Any(p => p is null))
        {
            throw new ArgumentException("Placements must not contain null elements.", nameof(placements));
        }

        Placements = placements.ToArray();
        var last = Placements[^1];
        TotalDuration = last.End;
        SpeechStart = Placements[0].Timing.LeadingSilence;
        SpeechEnd = last.End - last.Timing.TrailingSilence;
    }

    /// <summary>Fragments in playback order with their offsets.</summary>
    public IReadOnlyList<AudioFragmentPlacement> Placements { get; }

    /// <summary>Time from the start of the first fragment to the end of the last.</summary>
    public TimeSpan TotalDuration { get; }

    /// <summary>Offset at which audible speech begins (after the first fragment's leading silence).</summary>
    public TimeSpan SpeechStart { get; }

    /// <summary>Offset at which audible speech ends (before the last fragment's trailing silence).</summary>
    public TimeSpan SpeechEnd { get; }
}
