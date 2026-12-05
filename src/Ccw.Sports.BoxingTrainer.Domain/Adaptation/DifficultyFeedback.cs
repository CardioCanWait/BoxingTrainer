namespace Ccw.Sports.BoxingTrainer.Domain.Adaptation;

/// <summary>Answer to the post-workout question "how complex were the combinations?". Drives only the combination length step of the <see cref="AdaptationProfile"/>.</summary>
public enum DifficultyFeedback
{
    /// <summary>The combinations were too simple; complexity should rise.</summary>
    TooSimple = 1,

    /// <summary>The combinations were about right; no change.</summary>
    Right = 2,

    /// <summary>The combinations were too complex; complexity should drop.</summary>
    TooComplex = 3,
}
