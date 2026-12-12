using System.Collections.Immutable;
using Ccw.Sports.BoxingTrainer.Domain.Planning;
using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Customization;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Catalog;

/// <summary>
/// The built-in focus generation recipes and their deterministic conversion to planner requests. Each supported focus has exactly one recipe;
/// round shape and intensity come from <see cref="PureCustomWorkoutRequest"/> so Workouts and Customize stay aligned.
/// </summary>
public static class PureWorkoutTemplateCatalog
{
    /// <summary>One generation recipe for each canonical focus, in the shared focus order.</summary>
    public static ImmutableArray<WorkoutTemplate> All { get; } =
    [
        new("power-rounds", WorkoutObjective.SpeedAndPower),
        new("aerobic-base", WorkoutObjective.AerobicConditioning),
        new("interval-burner", WorkoutObjective.HighIntensityIntervalTraining),
        new("technique-basics", WorkoutObjective.Technique),
    ];

    /// <summary>Returns the template with the given id, or <see langword="null"/> when there is none.</summary>
    public static WorkoutTemplate? Find(string? id) =>
        All.FirstOrDefault(t => string.Equals(t.Id, id, StringComparison.Ordinal));

    /// <summary>The generation recipe for a focus, or <see langword="null"/> when the focus has no recipe.</summary>
    public static WorkoutTemplate? ForFocus(WorkoutObjective focus) =>
        All.FirstOrDefault(template => template.Objective == focus);

    /// <summary>
    /// Builds the planner request from the shared focus defaults and the user's sport, equipment, warm-up, cooldown and technique exclusions.
    /// </summary>
    public static WorkoutPlanRequest ToRequest(WorkoutTemplate template, UserPreferences preferences, int seed)
        => PureCustomWorkoutRequest.ToRequest(ToOptions(template, preferences), seed);

    /// <summary>Returns the shared focus defaults and user selections used by both customization and generated catalog workouts.</summary>
    public static CustomWorkoutOptions ToOptions(WorkoutTemplate template, UserPreferences preferences)
    {
        ArgumentNullException.ThrowIfNull(template);
        ArgumentNullException.ThrowIfNull(preferences);
        var defaults = PureCustomWorkoutRequest.Defaults(preferences.Sports, preferences.TrainingMode, preferences.ExcludedTechniqueIds) with
        {
            IncludeWarmUp = preferences.IncludeWarmUp,
            IncludeCoolDown = preferences.IncludeCoolDown,
            Sport = preferences.TemplateSport,
            SeedSport = preferences.TemplateSport,
        };
        return PureCustomWorkoutRequest.ForFocus(defaults, template.Objective);
    }

    /// <summary>Stable plan id for a template planned with the given seed.</summary>
    public static string PlanId(WorkoutTemplate template, UserPreferences preferences, int seed) =>
        $"{template.Id}-{preferences.TemplateSport.ToString().ToLowerInvariant()}-{preferences.TrainingMode.ToString().ToLowerInvariant()}-{seed}";
}
