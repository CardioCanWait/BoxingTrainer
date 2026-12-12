using System.Collections.Immutable;

namespace Ccw.Sports.BoxingTrainer.Domain.Workouts;

/// <summary>Defines the complete focus list shared by workout generation, customization, templates and goal discovery.</summary>
public static class WorkoutFocusCatalog
{
    /// <summary>The four supported workout focuses in their user-facing order.</summary>
    public static ImmutableArray<WorkoutObjective> All { get; } =
    [
        WorkoutObjective.SpeedAndPower,
        WorkoutObjective.AerobicConditioning,
        WorkoutObjective.HighIntensityIntervalTraining,
        WorkoutObjective.Technique,
    ];
}
