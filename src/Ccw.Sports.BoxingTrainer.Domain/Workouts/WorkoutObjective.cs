namespace Ccw.Sports.BoxingTrainer.Domain.Workouts;

/// <summary>
/// Training objective that shapes a whole workout (<see cref="WorkoutPlan.Objective"/>) or the focus of a single
/// round (<see cref="RoundPlan.Focus"/>). Rounds of one workout may carry different objectives.
/// </summary>
public enum WorkoutObjective
{
    /// <summary>Controlled combinations, deliberate repetition, quality over exhaustion.</summary>
    Technique = 1,

    /// <summary>Complex sequences and transitions between striking and defence.</summary>
    Coordination = 2,

    /// <summary>Fast combinations and short high-effort bursts with adequate recovery.</summary>
    SpeedAndExplosiveness = 3,

    /// <summary>Explosive striking efforts with appropriate intervals and rest.</summary>
    Power = 4,

    /// <summary>Longer periods of manageable, sustained effort.</summary>
    AerobicConditioning = 5,

    /// <summary>Repeated demanding intervals with controlled recovery.</summary>
    HighIntensityConditioning = 6,

    /// <summary>Sport-specific round structures with mixed attack and defence.</summary>
    FightOriented = 7,

    /// <summary>Striking drills combined with optional conditioning exercises.</summary>
    MixedConditioning = 8,
}
