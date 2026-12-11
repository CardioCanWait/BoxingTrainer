using Ccw.Sports.BoxingTrainer.Domain.Planning;
using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Catalog;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Sports;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Customization;

/// <summary>Limits and defaults for workout customization, and deterministic conversion of included technique choices into workout restrictions and planner requests.</summary>
public static class PureCustomWorkoutRequest
{
    /// <summary>Fewest rounds the screen offers.</summary>
    public const int MinRounds = 1;

    /// <summary>Most rounds the screen offers.</summary>
    public const int MaxRounds = 12;

    /// <summary>Shortest round in seconds the screen offers.</summary>
    public const int MinRoundSeconds = 30;

    /// <summary>Longest round in seconds the screen offers.</summary>
    public const int MaxRoundSeconds = 600;

    /// <summary>Step in seconds of the round length control.</summary>
    public const int RoundStepSeconds = 10;

    /// <summary>Shortest rest in seconds the screen offers.</summary>
    public const int MinRestSeconds = 15;

    /// <summary>Longest rest in seconds the screen offers.</summary>
    public const int MaxRestSeconds = 120;

    /// <summary>Step in seconds of the rest control.</summary>
    public const int RestStepSeconds = 5;

    /// <summary>Step of the rounds control: rounds are whole numbers.</summary>
    public const int RoundCountStep = 1;

    /// <summary>
    /// Snaps a raw control value to the nearest multiple of <paramref name="step"/> counted from <paramref name="min"/> and clamps it into [<paramref name="min"/>, <paramref name="max"/>];
    /// used by the sliders and by typed values so both land on the same grid.
    /// </summary>
    public static int Snap(double value, int min, int max, int step)
    {
        if (step <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(step), step, "The step must be positive.");
        }

        if (min > max)
        {
            throw new ArgumentOutOfRangeException(nameof(min), min, "The minimum must not exceed the maximum.");
        }

        if (double.IsNaN(value))
        {
            return min;
        }

        var steps = Math.Round((Math.Clamp(value, min, max) - min) / step, MidpointRounding.AwayFromZero);
        return Math.Clamp(min + ((int)steps * step), min, max);
    }

    /// <summary>Objectives the screen offers.</summary>
    public static IReadOnlyList<WorkoutObjective> Objectives { get; } =
    [
        WorkoutObjective.SpeedAndPower,
        WorkoutObjective.AerobicConditioning,
        WorkoutObjective.HighIntensityIntervalTraining,
        WorkoutObjective.Technique,
    ];

    /// <summary>
    /// Defaults shown first: a balanced intermediate-friendly workout for the user's sports and equipment mode, with the weapons none of the sports allows switched off.
    /// </summary>
    public static CustomWorkoutOptions Defaults(IReadOnlyList<CombatSport> sports, TrainingMode trainingMode, IEnumerable<string> excludedTechniqueIds)
    {
        var switchedOff = PureSportSelection.RestrictionsFor(sports);
        return new CustomWorkoutOptions(PureSportSelection.SportFor(sports, switchedOff), trainingMode, WorkoutObjective.Technique, SkillLevel.Intermediate,
            4, 4, TimeSpan.FromMinutes(3), TimeSpan.FromSeconds(45), [.. switchedOff], [.. excludedTechniqueIds])
        {
            ChosenSports = [.. sports],
        };
    }

    /// <summary>Applies the selected focus defaults while retaining the user's sport, equipment, skill and technique restrictions.</summary>
    public static CustomWorkoutOptions ForFocus(CustomWorkoutOptions options, WorkoutObjective focus)
    {
        ArgumentNullException.ThrowIfNull(options);
        var defaults = focus switch
        {
            WorkoutObjective.SpeedAndPower => (Rounds: 5, Seconds: 120, RestSeconds: 90, Intensity: 7),
            WorkoutObjective.AerobicConditioning => (Rounds: 4, Seconds: 240, RestSeconds: 45, Intensity: 5),
            WorkoutObjective.HighIntensityIntervalTraining => (Rounds: 8, Seconds: 30, RestSeconds: 30, Intensity: 8),
            WorkoutObjective.Technique => (Rounds: 4, Seconds: 180, RestSeconds: 45, Intensity: 4),
            _ => (Rounds: 4, Seconds: 180, RestSeconds: 45, Intensity: options.Intensity),
        };

        return Clamp(options with
        {
            Objective = focus,
            RoundCount = defaults.Rounds,
            RoundDuration = TimeSpan.FromSeconds(defaults.Seconds),
            Rest = TimeSpan.FromSeconds(defaults.RestSeconds),
            Intensity = defaults.Intensity,
        });
    }

    /// <summary>
    /// Builds the options from the raw controls of the customization screen on top of the defaults (which carry the sports, skill, intensity and excluded techniques):
    /// the picked objective, equipment mode, stepper values and included technique families, clamped into the offered ranges. The workout's sport follows the
    /// included families (see <see cref="PureSportSelection.SportFor"/>), except that a workout the screen was opened from keeps its sport while that allows them.
    /// </summary>
    public static CustomWorkoutOptions Compose(
        CustomWorkoutOptions defaults,
        int objectiveIndex,
        bool shadowboxing,
        double rounds,
        double roundSeconds,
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

        var sport = defaults.SeedSport is { } seed && PureSportSelection.Allows(seed, restrictions)
            ? seed
            : PureSportSelection.SportFor(defaults.ChosenSports, restrictions);
        return Clamp(defaults with
        {
            Sport = sport,
            Objective = Objectives[Math.Clamp(objectiveIndex, 0, Objectives.Count - 1)],
            TrainingMode = shadowboxing ? TrainingMode.Shadowboxing : TrainingMode.HeavyBag,
            RoundCount = Snap(rounds, MinRounds, MaxRounds, RoundCountStep),
            RoundDuration = TimeSpan.FromSeconds(Snap(roundSeconds, MinRoundSeconds, MaxRoundSeconds, RoundStepSeconds)),
            Rest = TimeSpan.FromSeconds(Snap(restSeconds, MinRestSeconds, MaxRestSeconds, RestStepSeconds)),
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
            SeedSport = plan.Sport,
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
        var roundSeconds = Snap(options.RoundDuration.TotalSeconds, MinRoundSeconds, MaxRoundSeconds, RoundStepSeconds);
        var restSeconds = Snap(options.Rest.TotalSeconds, MinRestSeconds, MaxRestSeconds, RestStepSeconds);
        return options with
        {
            RoundCount = Math.Clamp(options.RoundCount, MinRounds, MaxRounds),
            RoundDuration = TimeSpan.FromSeconds(roundSeconds),
            Rest = TimeSpan.FromSeconds(restSeconds),
            Intensity = Math.Clamp(options.Intensity, RoundPlan.MinDifficulty, RoundPlan.MaxDifficulty),
        };
    }

    /// <summary>
    /// Total workout time in whole minutes for the summary line, matching the workout as it will start: the warm-up and the cool-down, each with its transition
    /// rest, count only when the user has them switched on.
    /// </summary>
    public static int TotalMinutes(CustomWorkoutOptions options)
    {
        var started = TotalDuration(options)
            - (options.IncludeWarmUp ? TimeSpan.Zero : WarmUpCoolDownPlanner.WarmUpDuration(options.Skill, options.Intensity) + RestSchedulePolicy.TransitionRest)
            - (options.IncludeCoolDown ? TimeSpan.Zero : WarmUpCoolDownPlanner.CoolDownDuration(options.Intensity) + RestSchedulePolicy.TransitionRest);
        return (int)Math.Round(started.TotalMinutes, MidpointRounding.AwayFromZero);
    }

    /// <summary>The exact length of the planned workout for the chosen rounds and rests, including the warm-up, the cool-down and their transition rests.</summary>
    public static TimeSpan TotalDuration(CustomWorkoutOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        var rounds = (options.RoundDuration * options.RoundCount) + (options.Rest * Math.Max(0, options.RoundCount - 1));
        var wrap = WarmUpCoolDownPlanner.WarmUpDuration(options.Skill, options.Intensity) + WarmUpCoolDownPlanner.CoolDownDuration(options.Intensity)
            + (RestSchedulePolicy.TransitionRest * 2);
        return rounds + wrap;
    }

    /// <summary>Whether the chosen structure is short enough for the planner, which rejects workouts longer than <see cref="WorkoutDurationCaps.MaxWorkout"/>.</summary>
    public static bool FitsWorkoutLimit(CustomWorkoutOptions options) => TotalDuration(options) <= WorkoutDurationCaps.Default.MaxWorkout;

    /// <summary>The largest number of rounds, not above the chosen one, that keeps the workout within the planner's limit.</summary>
    public static int LargestFittingRounds(CustomWorkoutOptions options) =>
        LargestFitting(options.RoundCount, MinRounds, RoundCountStep, rounds => options with { RoundCount = rounds });

    /// <summary>The longest round length in seconds, not above the chosen one, that keeps the workout within the planner's limit.</summary>
    public static int LargestFittingRoundSeconds(CustomWorkoutOptions options) =>
        LargestFitting((int)options.RoundDuration.TotalSeconds, MinRoundSeconds, RoundStepSeconds, seconds => options with { RoundDuration = TimeSpan.FromSeconds(seconds) });

    /// <summary>The longest rest in seconds, not above the chosen one, that keeps the workout within the planner's limit.</summary>
    public static int LargestFittingRestSeconds(CustomWorkoutOptions options) =>
        LargestFitting((int)options.Rest.TotalSeconds, MinRestSeconds, RestStepSeconds, seconds => options with { Rest = TimeSpan.FromSeconds(seconds) });

    private static int LargestFitting(int chosen, int min, int step, Func<int, CustomWorkoutOptions> with)
    {
        for (var value = chosen; value > min; value -= step)
        {
            if (FitsWorkoutLimit(with(value)))
            {
                return value;
            }
        }

        return Math.Min(chosen, min);
    }

    /// <summary>The ids of the catalog techniques that belong to the restricted families, in ordinal order.</summary>
    public static IReadOnlyList<string> RestrictedTechniqueIds(IEnumerable<RestrictableCategory> restrictions)
    {
        ArgumentNullException.ThrowIfNull(restrictions);
        var categories = restrictions.Select(CategoryOf).ToHashSet();
        return TechniqueCatalog.Default.All
            .Where(t => categories.Contains(t.Category))
            .Select(t => t.Id)
            .OrderBy(id => id, StringComparer.Ordinal)
            .ToList();
    }

    /// <summary>Builds the planner request: independent focus rounds for the chosen objective, never using restricted or excluded techniques and trying to call every weapon left on.</summary>
    public static WorkoutPlanRequest ToRequest(CustomWorkoutOptions options, int seed)
    {
        var clamped = Clamp(options);
        var excluded = clamped.ExcludedTechniqueIds.Concat(RestrictedTechniqueIds(clamped.Restrictions)).Distinct(StringComparer.Ordinal);
        return new WorkoutPlanRequest(
            clamped.Sport,
            clamped.Skill,
            clamped.Objective,
            clamped.Objective is WorkoutObjective.Technique or WorkoutObjective.Technique ? ProgressionStrategy.TechnicalProgression : ProgressionStrategy.IndependentFocusRounds,
            clamped.RoundCount,
            clamped.RoundDuration,
            clamped.Intensity,
            seed,
            trainingMode: clamped.TrainingMode,
            emphasis: PureExclusionEmphasis.For(excluded),
            // Every weapon left switched on should actually be called, not only be allowed.
            coveredCategories: Enum.GetValues<RestrictableCategory>()
                .Where(weapon => weapon != RestrictableCategory.Defense && !clamped.Restrictions.Contains(weapon))
                .Select(CategoryOf));
    }

    /// <summary>The technique category a restriction switches off.</summary>
    public static TechniqueCategory CategoryOf(RestrictableCategory restriction) => restriction switch
    {
        RestrictableCategory.Kicks => TechniqueCategory.Kick,
        RestrictableCategory.Knees => TechniqueCategory.Knee,
        RestrictableCategory.Elbows => TechniqueCategory.Elbow,
        RestrictableCategory.Defense => TechniqueCategory.Defense,
        _ => throw new ArgumentOutOfRangeException(nameof(restriction), restriction, "Unknown restriction."),
    };
}
