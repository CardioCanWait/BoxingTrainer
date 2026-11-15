namespace Ccw.Sports.BoxingTrainer.Domain.Adaptation;

/// <summary>Answer to the post-workout question "how was the pace of the commands?". Drives only the command-pace dimension of the <see cref="AdaptationProfile"/>.</summary>
public enum PacingFeedback
{
    /// <summary>Commands came too slowly; the pace should rise.</summary>
    TooSlow = 1,

    /// <summary>The pace was right; no change.</summary>
    Right = 2,

    /// <summary>Commands came too fast; the pace should drop.</summary>
    TooFast = 3,
}
