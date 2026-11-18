using Ccw.Sports.BoxingTrainer.Domain.Planning;
using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Catalog;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Customization;

/// <summary>Limits and defaults for workout customization, and deterministic conversion of included technique choices into workout restrictions and planner requests.</summary>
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

    /// <summary>
    /// Builds the options from the raw controls of the customization screen on top of the defaults (which carry sport, skill, intensity and excluded techniques):
    /// the picked objective, equipment mode, stepper values and included technique families, clamped into the offered ranges.
    /// </summary>
    public static CustomWorkoutOptions Compose(
        CustomWorkoutOptions defaults,
        int objectiveIndex,
        bool shadowboxing,
        double rounds,
        double roundMinutes,
        double restSeconds,
        bool includeKicks,
        bool includeKnees,
        bool includeElbows,
        bool includeDefense)
    {
        ArgumentNullException.ThrowIfNull(defaults);
        var restrictions = new List<RestrictableCategory>();
        if (!includeKicks)
        {
            restrictions.Add(RestrictableCategory.Kicks);
        }

        if (!includeKnees)
        {
            restrictions.Add(RestrictableCategory.Knees);
        }

        if (!includeElbows)
        {
            restrictions.Add(RestrictableCategory.Elbows);
        }

        if (!includeDefense)
        {
            restrictions.Add(RestrictableCategory.Defense);
        }

        return Clamp(defaults with
        {
            Objective = Objectives[Math.Clamp(objectiveIndex, 0, Objectives.Count - 1)],
            TrainingMode = shadowboxing ? TrainingMode.Shadowboxing : TrainingMode.HeavyBag,
            RoundCount = (int)Math.Round(rounds),
            RoundDuration = TimeSpan.FromMinutes(Math.Round(roundMinutes)),
            Rest = TimeSpan.FromSeconds(Math.Round(restSeconds)),
            Restrictions = [.. restrictions],
        });
    }

    /// <summary>
    /// Reads the customization choices off an existing workout so the customization screen can open prefilled with its shape: the same sport, equipment mode, objective,
    /// skill and intensity, the number of main rounds, the first round's length and the rest after it (a single round has no between-round rest, so the default is kept), and every technique family the main rounds never use switched off
    /// (a boxing-only workout opens with kicks, knees and elbows off); the warm-up and cooldown are not read because the restrictions only shape the main rounds. The user's own excluded techniques are carried over from <paramref name="defaults"/>. The result is
    /// clamped into the offered ranges; planning it yields a new variation of the same shape, not the same combinations.
    /// </summary>
    public static CustomWorkoutOptions FromPlan(WorkoutPlan plan, CustomWorkoutOptions defaults)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(defaults);
        var used = plan.Rounds.SelectMany(round => round.Drills).SelectMany(drill => drill.Techniques).Select(t => t.Category).ToHashSet();
        var restrictions = new List<RestrictableCategory>();
        AddWhenUnused(restrictions, used, TechniqueCategory.Kick, RestrictableCategory.Kicks);
        AddWhenUnused(restrictions, used, TechniqueCategory.Knee, RestrictableCategory.Knees);
        AddWhenUnused(restrictions, used, TechniqueCategory.Elbow, RestrictableCategory.Elbows);
        AddWhenUnused(restrictions, used, TechniqueCategory.Defense, RestrictableCategory.Defense);

        var first = plan.Rounds[0];
        var betweenRoundRest = plan.Rounds.Length > 1 && first.RestAfter > TimeSpan.Zero ? first.RestAfter : defaults.Rest;
        return Clamp(defaults with
        {
            Sport = plan.Sport,
            TrainingMode = plan.TrainingMode,
            Objective = plan.Objective,
            Skill = plan.SkillLevel,
            Intensity = plan.Intensity,
            RoundCount = plan.Rounds.Length,
            RoundDuration = first.Duration,
            Rest = betweenRoundRest,
            Restrictions = [.. restrictions],
        });
    }

    private static void AddWhenUnused(List<RestrictableCategory> restrictions, HashSet<TechniqueCategory> used, TechniqueCategory category, RestrictableCategory restriction)
    {
        if (!used.Contains(category))
        {
            restrictions.Add(restriction);
        }
    }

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

    /// <summary>
    /// Total workout time in whole minutes for the summary line: the planner adds a warm-up and a cool-down (with their transition rests) around the chosen
    /// rounds and rests, so the estimate includes them and matches the planned workout's length.
    /// </summary>
    public static int TotalMinutes(CustomWorkoutOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        var rounds = (options.RoundDuration * options.RoundCount) + (options.Rest * Math.Max(0, options.RoundCount - 1));
        var wrap = WarmUpCoolDownPlanner.WarmUpDuration(options.Skill, options.Intensity) + WarmUpCoolDownPlanner.CoolDownDuration(options.Intensity)
            + (RestSchedulePolicy.TransitionRest * 2);
        return (int)Math.Round((rounds + wrap).TotalMinutes, MidpointRounding.AwayFromZero);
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
