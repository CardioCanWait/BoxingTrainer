namespace Ccw.Boxing.BoxingTrainer.Domain.Adaptation;

/// <summary>Which way a single adaptation dimension was last pushed. Remembered by the <see cref="AdaptationProfile"/> so a reversal right after a push can be damped instead of making the profile oscillate.</summary>
public enum AdaptationDirection
{
    /// <summary>The dimension was lowered.</summary>
    Lower = -1,

    /// <summary>The dimension was left unchanged.</summary>
    Hold = 0,

    /// <summary>The dimension was raised.</summary>
    Raise = 1,
}
