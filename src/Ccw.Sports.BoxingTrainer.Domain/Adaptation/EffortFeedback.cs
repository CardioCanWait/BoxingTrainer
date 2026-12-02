namespace Ccw.Sports.BoxingTrainer.Domain.Adaptation;

/// <summary>
/// Answer to the post-workout question "how hard was it?" given on a three-position slider. It is turned into an exertion rating by
/// <see cref="WorkoutFeedback.FromEffort"/>, so the adaptation rules keep working on the same 1 to 10 scale; only the intensity dimension of the
/// <see cref="AdaptationProfile"/> is driven by it.
/// </summary>
public enum EffortFeedback
{
    /// <summary>The session was easy; the intensity should rise.</summary>
    Easy = 1,

    /// <summary>The effort was about right; no change.</summary>
    Right = 2,

    /// <summary>The session was too hard; the intensity should drop.</summary>
    TooHard = 3,
}
