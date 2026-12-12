using System.Collections.Immutable;

namespace Ccw.Sports.BoxingTrainer.Domain.Workouts;

/// <summary>Defines each workout focus and its shared customization and generation defaults for all workout experiences.</summary>
public static class WorkoutFocusCatalog
{
    /// <summary>The four supported workout focuses and their shared numeric rules in user-facing order.</summary>
    public static ImmutableArray<WorkoutFocusDefinition> Definitions { get; } =
    [
        new(WorkoutObjective.SpeedAndPower, 5, TimeSpan.FromMinutes(2), TimeSpan.FromSeconds(90), 7, 4),
        new(WorkoutObjective.AerobicConditioning, 4, TimeSpan.FromMinutes(4), TimeSpan.FromSeconds(45), 5, 4),
        new(WorkoutObjective.HighIntensityIntervalTraining, 8, TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(30), 8, 3),
        new(WorkoutObjective.Technique, 4, TimeSpan.FromMinutes(3), TimeSpan.FromSeconds(45), 4, null),
    ];

    /// <summary>The supported focus identifiers in their user-facing order.</summary>
    public static ImmutableArray<WorkoutObjective> All { get; } = [.. Definitions.Select(definition => definition.Objective)];

    /// <summary>Returns the shared definition for <paramref name="objective"/>.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The objective is not a supported focus.</exception>
    public static WorkoutFocusDefinition For(WorkoutObjective objective) =>
        Definitions.FirstOrDefault(definition => definition.Objective == objective)
        ?? throw new ArgumentOutOfRangeException(nameof(objective), objective, "Unknown workout focus.");
}

/// <summary>Numeric customization defaults and maximum generated combination length for one workout focus.</summary>
/// <param name="Objective">The focus governed by this definition.</param>
/// <param name="DefaultRoundCount">The round count initially loaded into Customize.</param>
/// <param name="DefaultRoundDuration">The duration initially loaded into Customize.</param>
/// <param name="DefaultRest">The default rest and the unscaled rest-schedule basis.</param>
/// <param name="DefaultIntensity">The intensity initially loaded into Customize.</param>
/// <param name="MaximumCombinationLength">The generation limit, or null when the focus follows the skill-level limit.</param>
public sealed record WorkoutFocusDefinition(
    WorkoutObjective Objective,
    int DefaultRoundCount,
    TimeSpan DefaultRoundDuration,
    TimeSpan DefaultRest,
    int DefaultIntensity,
    int? MaximumCombinationLength);
