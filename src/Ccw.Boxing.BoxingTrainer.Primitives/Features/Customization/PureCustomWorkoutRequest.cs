using Ccw.Boxing.BoxingTrainer.Domain.Planning;
using Ccw.Boxing.BoxingTrainer.Domain.Techniques;
using Ccw.Boxing.BoxingTrainer.Domain.Workouts;
using Ccw.Boxing.BoxingTrainer.Primitives.Features.Catalog;

namespace Ccw.Boxing.BoxingTrainer.Primitives.Features.Customization;

/// <summary>Limits and defaults of the customization screen plus the deterministic conversion of <see cref="CustomWorkoutOptions"/> into a planner request.</summary>
public static class PureCustomWorkoutRequest
{
    /// <summary>Fewest rounds the screen offers.</summary>
    public const int MinRounds = 1;

    /// <summary>Most rounds the screen offers.</summary>
    public const int MaxRounds = 12;

    /// <summary>Shortest round in minutes the screen offers.</summary>
    public const int MinRoundMinutes = 1;

    /// <summary>Longest round in minutes the screen offers.</summary>
    public const int MaxRoundMinutes = 5;

    /// <summary>Shortest rest in seconds the screen offers.</summary>
    public const int MinRestSeconds = 15;

    /// <summary>Longest rest in seconds the screen offers.</summary>
    public const int MaxRestSeconds = 120;

    /// <summary>Step in seconds of the rest control.</summary>
    public const int RestStepSeconds = 15;

    /// <summary>Objectives the screen offers.</summary>
    public static IReadOnlyList<WorkoutObjective> Objectives { get; } = Enum.GetValues<WorkoutObjective>();

    /// <summary>Defaults shown first: a balanced intermediate-friendly workout for the user's sport and equipment mode.</summary>
    public static CustomWorkoutOptions Defaults(CombatSport sport, TrainingMode trainingMode, IEnumerable<string> excludedTechniqueIds) =>
        new(sport, trainingMode, WorkoutObjective.MixedConditioning, SkillLevel.Intermediate, 5, 4, TimeSpan.FromMinutes(3), TimeSpan.FromSeconds(60),
            [], [.. excludedTechniqueIds]);

    /// <summary>Clamps every numeric choice into the range the planner and the screen accept.</summary>
    public static CustomWorkoutOptions Clamp(CustomWorkoutOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        var minutes = Math.Clamp((int)Math.Round(options.RoundDuration.TotalMinutes), MinRoundMinutes, MaxRoundMinutes);
        var restSeconds = Math.Clamp((int)Math.Round(options.Rest.TotalSeconds / RestStepSeconds) * RestStepSeconds, MinRestSeconds, MaxRestSeconds);
        return options with
        {
            RoundCount = Math.Clamp(options.RoundCount, MinRounds, MaxRounds),
            RoundDuration = TimeSpan.FromMinutes(minutes),
            Rest = TimeSpan.FromSeconds(restSeconds),
            Intensity = Math.Clamp(options.Intensity, RoundPlan.MinDifficulty, RoundPlan.MaxDifficulty),
        };
    }

    /// <summary>Total training time in whole minutes (rounds plus rests) for the summary line of the screen.</summary>
    public static int TotalMinutes(CustomWorkoutOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        var total = (options.RoundDuration * options.RoundCount) + (options.Rest * Math.Max(0, options.RoundCount - 1));
        return (int)Math.Round(total.TotalMinutes, MidpointRounding.AwayFromZero);
    }

    /// <summary>The ids of the catalog techniques that belong to the restricted families, in ordinal order.</summary>
    public static IReadOnlyList<string> RestrictedTechniqueIds(IEnumerable<RestrictableCategory> restrictions)
    {
        ArgumentNullException.ThrowIfNull(restrictions);
        var categories = restrictions.Select(ToCategory).ToHashSet();
        return TechniqueCatalog.Default.All
            .Where(t => categories.Contains(t.Category))
            .Select(t => t.Id)
            .OrderBy(id => id, StringComparer.Ordinal)
            .ToList();
    }

    /// <summary>Builds the planner request: independent focus rounds for the chosen objective, never using restricted or excluded techniques.</summary>
    public static WorkoutPlanRequest ToRequest(CustomWorkoutOptions options, int seed)
    {
        var clamped = Clamp(options);
        var excluded = clamped.ExcludedTechniqueIds.Concat(RestrictedTechniqueIds(clamped.Restrictions)).Distinct(StringComparer.Ordinal);
        return new WorkoutPlanRequest(
            clamped.Sport,
            clamped.Skill,
            clamped.Objective,
            clamped.Objective is WorkoutObjective.Technique or WorkoutObjective.FightOriented ? ProgressionStrategy.TechnicalProgression : ProgressionStrategy.IndependentFocusRounds,
            clamped.RoundCount,
            clamped.RoundDuration,
            clamped.Intensity,
            seed,
            trainingMode: clamped.TrainingMode,
            emphasis: PureExclusionEmphasis.For(excluded));
    }

    private static TechniqueCategory ToCategory(RestrictableCategory restriction) => restriction switch
    {
        RestrictableCategory.Kicks => TechniqueCategory.Kick,
        RestrictableCategory.Knees => TechniqueCategory.Knee,
        RestrictableCategory.Elbows => TechniqueCategory.Elbow,
        RestrictableCategory.Defense => TechniqueCategory.Defense,
        _ => throw new ArgumentOutOfRangeException(nameof(restriction), restriction, "Unknown restriction."),
    };
}
