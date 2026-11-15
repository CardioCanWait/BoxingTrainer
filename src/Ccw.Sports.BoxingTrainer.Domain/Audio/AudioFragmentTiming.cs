using Ccw.Sports.BoxingTrainer.Domain.Workouts;

namespace Ccw.Sports.BoxingTrainer.Domain.Audio;

/// <summary>
/// Timing metadata of one recorded fragment, as listed in an <see cref="AudioManifest"/>. <see cref="Duration"/> is the
/// full length of the recording; the leading and trailing silences are the parts of it that carry no speech. When
/// fragments are concatenated into one cue, that silence is what lets a scheduler tighten the join (see the cue timing
/// module in Primitives) without clipping words.
/// </summary>
public sealed record AudioFragmentTiming
{
    /// <summary>Creates validated timing; both silences together must be shorter than the recording.</summary>
    public AudioFragmentTiming(TimeSpan duration, TimeSpan leadingSilence = default, TimeSpan trailingSilence = default)
    {
        Duration = Guard.Positive(duration, nameof(duration));
        LeadingSilence = Guard.NotNegative(leadingSilence, nameof(leadingSilence));
        TrailingSilence = Guard.NotNegative(trailingSilence, nameof(trailingSilence));
        if (LeadingSilence + TrailingSilence >= Duration)
        {
            throw new DomainValidationException("Leading and trailing silence together must be shorter than the fragment duration.");
        }
    }

    /// <summary>Total length of the recording.</summary>
    public TimeSpan Duration { get; }

    /// <summary>Silence at the start of the recording.</summary>
    public TimeSpan LeadingSilence { get; }

    /// <summary>Silence at the end of the recording.</summary>
    public TimeSpan TrailingSilence { get; }

    /// <summary>Length of the actual speech: duration minus both silences.</summary>
    public TimeSpan SpeechDuration => Duration - LeadingSilence - TrailingSilence;
}
