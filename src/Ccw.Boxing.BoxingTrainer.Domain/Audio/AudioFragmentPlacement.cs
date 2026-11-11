namespace Ccw.Boxing.BoxingTrainer.Domain.Audio;

/// <summary>
/// One fragment inside a measured cue: which fragment, when it starts relative to the start of the cue and its
/// manifest timing. Produced by the cue timing module; carries no storage information.
/// </summary>
/// <param name="Key">The fragment spoken.</param>
/// <param name="Offset">Start of the fragment relative to the start of the cue.</param>
/// <param name="Timing">Manifest timing of the fragment.</param>
public sealed record AudioFragmentPlacement(AudioFragmentKey Key, TimeSpan Offset, AudioFragmentTiming Timing)
{
    /// <summary>End of the fragment relative to the start of the cue.</summary>
    public TimeSpan End => Offset + Timing.Duration;
}
