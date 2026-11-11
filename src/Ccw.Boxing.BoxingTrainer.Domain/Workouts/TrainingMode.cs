namespace Ccw.Boxing.BoxingTrainer.Domain.Workouts;

/// <summary>Training environment; bag-dependent exercises are not prescribed for shadowboxing.</summary>
public enum TrainingMode
{
    /// <summary>Training against a heavy bag.</summary>
    HeavyBag = 1,

    /// <summary>Shadowboxing without equipment.</summary>
    Shadowboxing = 2,
}
