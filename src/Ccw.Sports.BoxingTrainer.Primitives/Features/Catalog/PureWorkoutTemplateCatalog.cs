using System.Collections.Immutable;
using Ccw.Sports.BoxingTrainer.Domain.Generation;
using Ccw.Sports.BoxingTrainer.Domain.Planning;
using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Catalog;

/// <summary>
/// The built-in template catalog and the deterministic conversion of a template plus the user's preferences into a <see cref="WorkoutPlanRequest"/>.
/// The catalog is plain data, so the catalog screen needs no I/O and works offline; <c>WorkoutCatalogService</c> hands the request to the planner.
/// </summary>
public static class PureWorkoutTemplateCatalog
{
    private static readonly TimeSpan Two = TimeSpan.FromMinutes(2);
    private static readonly TimeSpan Three = TimeSpan.FromMinutes(3);

    /// <summary>All templates in display order, grouped by <see cref="TemplateGroup"/> order.</summary>
    public static ImmutableArray<WorkoutTemplate> All { get; } =
    [
        new("technique-basics", TemplateGroup.Technique, WorkoutObjective.Technique, SkillLevel.Beginner, ProgressionStrategy.TechnicalProgression, 3, Two, 3),
        new("technique-combinations", TemplateGroup.Technique, WorkoutObjective.Technique, SkillLevel.Intermediate, ProgressionStrategy.TechnicalProgression, 4, Three, 4),
        new("coordination-flow", TemplateGroup.Technique, WorkoutObjective.Coordination, SkillLevel.Beginner, ProgressionStrategy.IndependentFocusRounds, 4, Two, 3),
        new("speed-hands", TemplateGroup.Speed, WorkoutObjective.SpeedAndExplosiveness, SkillLevel.Intermediate, ProgressionStrategy.IndependentFocusRounds, 4, Two, 6),
        new("power-rounds", TemplateGroup.Speed, WorkoutObjective.Power, SkillLevel.Intermediate, ProgressionStrategy.IndependentFocusRounds, 4, Three, 7),
        new("aerobic-base", TemplateGroup.Conditioning, WorkoutObjective.AerobicConditioning, SkillLevel.Beginner, ProgressionStrategy.IndependentFocusRounds, 5, Three, 4),
        new("interval-burner", TemplateGroup.Conditioning, WorkoutObjective.HighIntensityConditioning, SkillLevel.Intermediate, ProgressionStrategy.IndependentFocusRounds, 6, Two, 8),
        new("mixed-conditioning", TemplateGroup.Conditioning, WorkoutObjective.MixedConditioning, SkillLevel.Beginner, ProgressionStrategy.IndependentFocusRounds, 5, Three, 5),
        new("fight-simulation", TemplateGroup.Fighting, WorkoutObjective.FightOriented, SkillLevel.Advanced, ProgressionStrategy.TechnicalProgression, 6, Three, 7),
    ];

    /// <summary>The groups that contain at least one template, in display order.</summary>
    public static ImmutableArray<TemplateGroup> Groups { get; } =
        [.. All.Select(t => t.Group).Distinct().OrderBy(g => g)];

    /// <summary>Returns the template with the given id, or <see langword="null"/> when there is none.</summary>
    public static WorkoutTemplate? Find(string? id) =>
        All.FirstOrDefault(t => string.Equals(t.Id, id, StringComparison.Ordinal));

    /// <summary>The templates of one group in display order.</summary>
    public static ImmutableArray<WorkoutTemplate> InGroup(TemplateGroup group) =>
        [.. All.Where(t => t.Group == group)];

    /// <summary>
    /// Builds the planner request for a template on the sport picked for templates and the user's training mode, never using the techniques the user excluded in the preferences.
    /// </summary>
    public static WorkoutPlanRequest ToRequest(WorkoutTemplate template, UserPreferences preferences, int seed)
    {
        ArgumentNullException.ThrowIfNull(template);
        ArgumentNullException.ThrowIfNull(preferences);
        return new WorkoutPlanRequest(
            preferences.TemplateSport,
            template.Skill,
            template.Objective,
            template.Strategy,
            template.RoundCount,
            template.RoundDuration,
            template.Intensity,
            seed,
            trainingMode: preferences.TrainingMode,
            emphasis: PureExclusionEmphasis.For(preferences.ExcludedTechniqueIds));
    }

    /// <summary>Stable plan id for a template planned with the given seed.</summary>
    public static string PlanId(WorkoutTemplate template, UserPreferences preferences, int seed) =>
        $"{template.Id}-{preferences.TemplateSport.ToString().ToLowerInvariant()}-{preferences.TrainingMode.ToString().ToLowerInvariant()}-{seed}";
}
