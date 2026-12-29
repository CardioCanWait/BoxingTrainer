using System.Globalization;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services;
using Ccw.Sports.BoxingTrainer.Domain.Audio;
using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Favorites;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Home;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Language;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Techniques;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Workouts;

namespace Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;

/// <summary>
/// Turns workout domain values (objectives and plans) into the localized texts the screens show. It reads <see cref="AppResources"/> on
/// every call so the texts follow the language chosen at runtime, and keeps that lookup out of the view models, which only assign the results.
/// Technique names say left and right according to the user's stance, read from <see cref="FighterStanceService"/> (orthodox without one).
/// </summary>
public sealed class WorkoutTexts(FighterStanceService? fighterStance = null)
{
    // The non-breaking space keeps the dot with the part before it, so a narrow card breaks between the parts.
    private const string ExtraPartSeparator = "\u00a0· ";

    private static readonly string[] HomeCardImages =
    [
        "home_goal_technique.jpg", "home_goal_high_intensity.jpg", "home_goal_oxygen.jpg", "home_goal_coordination.jpg",
        "home_athlete_young_black_male.jpg", "home_athlete_older_white_male.jpg", "home_athlete_black_female_long_guard.jpg", "home_athlete_white_female.jpg",
    ];
    /// <summary>The user's saved stance, by which technique names say left and right.</summary>
    public FighterStance Stance => fighterStance?.Handle(new GetFighterStanceQuery()) ?? FighterStance.Orthodox;

    /// <summary>The localized name of a training objective.</summary>
    public string ObjectiveName(WorkoutObjective objective) => objective switch
    {
        WorkoutObjective.Technique => AppResources.ObjectiveTechnique,
        WorkoutObjective.SpeedAndPower => AppResources.ObjectiveSpeed,
        WorkoutObjective.AerobicConditioning => AppResources.ObjectiveAerobic,
        WorkoutObjective.HighIntensityIntervalTraining => AppResources.ObjectiveHighIntensity,
        _ => throw new ArgumentOutOfRangeException(nameof(objective), objective, "Unknown objective."),
    };

    /// <summary>Returns the localized title for a named authored workout, or its focus name when it has no authored title.</summary>
    public string AuthoredWorkoutName(WorkoutPlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        return plan.Id switch
        {
            "boxing-bag-combination-progressions" => AppResources.WorkoutNameBoxingCombinations,
            "kickboxing-bag-transition-progressions" => AppResources.WorkoutNameKickboxingTransitions,
            "muay-thai-bag-strike-transitions" => AppResources.WorkoutNameMuayThaiTransitions,
            "kickboxing-four-level-overload" => AppResources.WorkoutNameFourLevelOverload,
            _ => ObjectiveName(plan.Objective),
        };
    }

    /// <summary>
    /// The localized summary of a plan (see <see cref="Summary(int, WorkoutTimeSplit)"/>). The lengths are those of the plan as it would run, so a stored warm-up or
    /// cool-down with strikes counts with its replacement (<see cref="PureCalmBlocks"/>).
    /// </summary>
    public string Summary(WorkoutPlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        return Summary(plan.Rounds.Length, PureWorkoutSplit.Of(PureCalmBlocks.Preview(plan)));
    }

    /// <summary>The Home summary of the sport and workout rounds, excluding optional warm-up and cool-down blocks.</summary>
    public string HomeSummary(WorkoutPlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        var workout = PureWorkoutSplit.Of(PureCalmBlocks.Preview(plan)).Workout;
        var summary = Summary(plan.Rounds.Length, PureWorkoutSummary.Minutes(workout));
        return string.Format(AppResources.Culture ?? CultureInfo.CurrentUICulture, AppResources.WorkoutSportSummaryFormat, SportName(plan.Sport), summary);
    }

    /// <summary>The localized summary line for a given number of rounds and total minutes.</summary>
    public string Summary(int rounds, int minutes) =>
        PurePluralFormat.Format(AppResources.Culture ?? CultureInfo.CurrentUICulture, AppResources.WorkoutSummaryFormat, rounds, minutes);

    /// <summary>
    /// The summary line with the workout's own minutes, followed, when the workout has them, by a second line with the warm-up and cool-down minutes, for example
    /// "4 rounds · 15 min" and "Warm-up +4 min · Cooldown +3 min". A line can only wrap between the two parts.
    /// </summary>
    public string Summary(int rounds, WorkoutTimeSplit split)
    {
        ArgumentNullException.ThrowIfNull(split);
        var workout = Summary(rounds, PureWorkoutSummary.Minutes(split.Workout));
        var extras = string.Join(ExtraPartSeparator, new[]
        {
            ExtraPart(AppResources.ActiveWorkoutPhaseWarmUp, split.WarmUp),
            ExtraPart(AppResources.ActiveWorkoutPhaseCoolDown, split.CoolDown),
        }.OfType<string>());
        return extras.Length == 0 ? workout : string.Concat(workout, "\n", extras);
    }

    private static string? ExtraPart(string name, TimeSpan duration) => duration > TimeSpan.Zero
        ? string.Format(AppResources.Culture ?? CultureInfo.CurrentUICulture, AppResources.WorkoutExtraPartFormat, name, PureWorkoutSummary.Minutes(duration))
        : null;

    /// <summary>The localized name of a combat sport.</summary>
    public string SportName(CombatSport sport) => sport switch
    {
        CombatSport.Boxing => AppResources.SportBoxing,
        CombatSport.Kickboxing => AppResources.SportKickboxing,
        CombatSport.MuayThai => AppResources.SportMuayThai,
        _ => throw new ArgumentOutOfRangeException(nameof(sport), sport, "Unknown sport."),
    };

    /// <summary>The summary line that also names the sport, for example "Muay Thai · 4 rounds · 15 min"; used where workouts of different sports can appear.</summary>
    public string SportSummary(WorkoutPlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        return string.Format(AppResources.Culture ?? CultureInfo.CurrentUICulture, AppResources.WorkoutSportSummaryFormat, SportName(plan.Sport), Summary(plan));
    }

    /// <summary>A compact Home chooser summary that distinguishes plans with the same sport, rounds and duration by their authored skill level.</summary>
    public string ChooserSummary(WorkoutPlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        var culture = AppResources.Culture ?? CultureInfo.CurrentUICulture;
        var level = string.Format(culture, AppResources.WorkoutSkillLevelFormat, (int)plan.SkillLevel);
        return string.Concat(SportSummary(plan), " · ", level);
    }

    /// <summary>The choices a screen offers for the given sports, in the given order; those matched by <paramref name="isSelected"/> start selected.</summary>
    public IReadOnlyList<SportOption> CreateSportOptions(IEnumerable<CombatSport> sports, Func<CombatSport, bool> isSelected)
    {
        ArgumentNullException.ThrowIfNull(sports);
        ArgumentNullException.ThrowIfNull(isSelected);
        return [.. sports.Select(sport => new SportOption(sport, SportName(sport), isSelected(sport)))];
    }

    /// <summary>The localized names of the given objectives, in order.</summary>
    public IReadOnlyList<string> ObjectiveNames(IEnumerable<WorkoutObjective> objectives)
    {
        ArgumentNullException.ThrowIfNull(objectives);
        return [.. objectives.Select(ObjectiveName)];
    }

    /// <summary>The localized label of the rounds stepper, for example "Rounds: 4".</summary>
    public string RoundsLabel(int rounds) => string.Format(AppResources.Culture ?? CultureInfo.CurrentUICulture, AppResources.CustomizeRoundsFormat, rounds);

    /// <summary>The accessibility label of the round length slider: its title followed by the clock value, for example "Round length 2:30".</summary>
    public string RoundLengthLabel(string clock) => string.Concat(AppResources.CustomizeRoundLengthLabel, " ", clock);

    /// <summary>The localized label of the rest stepper, for example "Rest: 60 s".</summary>
    public string RestLabel(int seconds) => string.Format(AppResources.Culture ?? CultureInfo.CurrentUICulture, AppResources.CustomizeRestFormat, seconds);

    /// <summary>
    /// The localized name of a technique in the user's stance, saying left or right for a technique that has a side; an unknown key is shown as it is
    /// rather than hiding part of a combination.
    /// </summary>
    public string TechniqueName(string techniqueId) => Name(techniqueId, PureFighterStance.IsLeft(true, Stance));

    /// <summary>
    /// The localized names of one combination's techniques, in order, used by the workout summary and by the active workout screen. Each move follows the
    /// stance saved for the run.
    /// </summary>
    /// <param name="techniqueIds">The technique ids of the combination.</param>
    /// <param name="stance">The stance to write for; the saved one when omitted.</param>
    public IReadOnlyList<string> TechniqueNames(IReadOnlyList<string> techniqueIds, FighterStance? stance = null)
    {
        var leadIsLeft = PureFighterStance.LeadIsLeft(techniqueIds, stance ?? Stance, TechniqueCatalog.Default);
        return [.. techniqueIds.Select((id, index) => Name(id, leadIsLeft[index]))];
    }

    /// <summary>
    /// The moves of a drill's combination as the screen writes them, in order: localized names, for example "Jab", "Cross", "Left hook", and in
    /// <see cref="TechniqueCueStyle.Numbers"/> the six standard punches as their numbers, matching what the coach says.
    /// </summary>
    /// <param name="drill">The drill whose combination is written.</param>
    /// <param name="cueStyle">Names or standard punch numbers.</param>
    /// <param name="stance">The stance of the run; the saved one when omitted.</param>
    public IReadOnlyList<string> MoveNames(DrillPlan drill, TechniqueCueStyle cueStyle = TechniqueCueStyle.Names, FighterStance? stance = null)
    {
        ArgumentNullException.ThrowIfNull(drill);
        string[] ids = [.. drill.Techniques.Select(technique => technique.TechniqueId).Where(TechniqueCatalog.Default.Contains)];
        var names = TechniqueNames(ids, stance);
        return [.. ids.Select((id, index) => cueStyle == TechniqueCueStyle.Numbers && PureSpokenTechniques.NumberFor(id) is { } number
            ? number.ToString(AppResources.Culture ?? CultureInfo.CurrentUICulture)
            : names[index])];
    }

    /// <summary>The picture file of a home goal card.</summary>
    public static string GoalImage(WorkoutObjective objective) => objective switch
    {
        WorkoutObjective.Technique => "goal_technique.jpg",
        WorkoutObjective.HighIntensityIntervalTraining or WorkoutObjective.SpeedAndPower => "goal_high_intensity.jpg",
        WorkoutObjective.AerobicConditioning => "goal_oxygen.jpg",
        _ => throw new ArgumentOutOfRangeException(nameof(objective), objective, "Unknown workout objective."),
    };

    /// <summary>Builds a localized compact card for a curated workout or template proposal.</summary>
    public GoalCard CreateProposalCard(WorkoutPlan plan, int position, string? image = null)
    {
        ArgumentNullException.ThrowIfNull(plan);
        return new GoalCard(ObjectiveName(plan.Objective), FocusDescription(plan.Objective), HomeSummary(plan), image ?? GoalImage(plan.Objective), plan, position);
    }

    /// <summary>Returns a daily stable randomized sequence of distinct photographs for all visible Home workout cards.</summary>
    public static IReadOnlyList<string> HomeCardImageSet(DateOnly localDate, int count) =>
        PureHomeCardImageSelection.Select(HomeCardImages, localDate, count);

    /// <summary>Builds the localized hero card for a curated workout or template proposal.</summary>
    public WorkoutCard CreateProposalHeroCard(WorkoutPlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        return new WorkoutCard(ObjectiveName(plan.Objective), HomeSummary(plan), plan);
    }

    /// <summary>Shared description for a focus wherever it appears, including Home goals and Workouts.</summary>
    public string FocusDescription(WorkoutObjective objective) => objective switch
    {
        WorkoutObjective.Technique => AppResources.FocusTechniqueDescription,
        WorkoutObjective.HighIntensityIntervalTraining => AppResources.FocusHighIntensityDescription,
        WorkoutObjective.AerobicConditioning => AppResources.FocusAerobicDescription,
        WorkoutObjective.SpeedAndPower => AppResources.FocusSpeedAndPowerDescription,
        _ => throw new ArgumentOutOfRangeException(nameof(objective), objective, "Unknown objective."),
    };

    /// <summary>Builds list rows for curated workouts, naming each one's sport; a plan found in <paramref name="favorites"/> gets that favorite's id so its star shows as set.</summary>
    public IReadOnlyList<WorkoutRow> CreateRows(IEnumerable<WorkoutPlan> plans, IReadOnlyList<FavoriteWorkout> favorites)
    {
        ArgumentNullException.ThrowIfNull(plans);
        ArgumentNullException.ThrowIfNull(favorites);
        return [.. plans.Select(p => new WorkoutRow(AuthoredWorkoutName(p), SportSummary(p), p, PureFavoriteMatch.FavoriteIdFor(favorites, p)))];
    }

    /// <summary>Builds list rows for saved favorites, titled by the favorite's own name when it has one.</summary>
    public IReadOnlyList<WorkoutRow> CreateFavoriteRows(IEnumerable<FavoriteWorkout> favorites)
    {
        ArgumentNullException.ThrowIfNull(favorites);
        return [.. favorites.Select(f => new WorkoutRow(f.Name ?? ObjectiveName(f.Plan.Objective), Summary(f.Plan), f.Plan, f.Id))];
    }

    /// <summary>Builds the history list rows.</summary>
    public IReadOnlyList<HistoryRow> CreateHistoryRows(IEnumerable<WorkoutHistoryEntry> entries, IReadOnlyList<FavoriteWorkout> favorites)
    {
        ArgumentNullException.ThrowIfNull(entries);
        ArgumentNullException.ThrowIfNull(favorites);
        var culture = AppResources.Culture ?? CultureInfo.CurrentUICulture;
        return [.. entries.Select(e => new HistoryRow(
            ObjectiveName(e.Objective),
            string.Format(culture, AppResources.HistoryEntryFormat, e.CompletedAt.ToLocalTime().ToString("d", culture), PureWorkoutSummary.Minutes(e.Duration)),
            e.Status == WorkoutCompletionStatus.Completed ? AppResources.HistoryStatusCompleted : AppResources.HistoryStatusEndedEarly,
            e.Plan,
            e.Plan is null ? null : PureFavoriteMatch.FavoriteIdFor(favorites, e.Plan)))];
    }

    /// <summary>The localized name of a technique: punches here, the other strikes and movements in the methods it falls through to.</summary>
    private static string Name(string techniqueId, bool leadIsLeft) => techniqueId switch
    {
        "jab" => leadIsLeft ? AppResources.TechniqueJab : AppResources.TechniqueJabSouthpaw,
        "cross" => leadIsLeft ? AppResources.TechniqueCross : AppResources.TechniqueCrossSouthpaw,
        "lead-hook" => leadIsLeft ? AppResources.TechniqueLeftHook : AppResources.TechniqueRightHook,
        "rear-hook" => leadIsLeft ? AppResources.TechniqueRightHook : AppResources.TechniqueLeftHook,
        "lead-uppercut" => leadIsLeft ? AppResources.TechniqueLeftUppercut : AppResources.TechniqueRightUppercut,
        "rear-uppercut" => leadIsLeft ? AppResources.TechniqueRightUppercut : AppResources.TechniqueLeftUppercut,
        "body-jab" => leadIsLeft ? AppResources.TechniqueBodyJab : AppResources.TechniqueBodyJabSouthpaw,
        "body-cross" => leadIsLeft ? AppResources.TechniqueBodyCross : AppResources.TechniqueBodyCrossSouthpaw,
        "lead-body-hook" => leadIsLeft ? AppResources.TechniqueLeftBodyHook : AppResources.TechniqueRightBodyHook,
        "rear-body-hook" => leadIsLeft ? AppResources.TechniqueRightBodyHook : AppResources.TechniqueLeftBodyHook,
        _ => KickOrElbowName(techniqueId, leadIsLeft),
    };

    private static string KickOrElbowName(string techniqueId, bool leadIsLeft) => techniqueId switch
    {
        "lead-teep" => leadIsLeft ? AppResources.TechniqueLeftTeep : AppResources.TechniqueRightTeep,
        "rear-teep" => leadIsLeft ? AppResources.TechniqueRightTeep : AppResources.TechniqueLeftTeep,
        "lead-low-kick" => leadIsLeft ? AppResources.TechniqueLeftLowKick : AppResources.TechniqueRightLowKick,
        "rear-low-kick" => leadIsLeft ? AppResources.TechniqueRightLowKick : AppResources.TechniqueLeftLowKick,
        "lead-middle-kick" => leadIsLeft ? AppResources.TechniqueLeftMiddleKick : AppResources.TechniqueRightMiddleKick,
        "rear-middle-kick" => leadIsLeft ? AppResources.TechniqueRightMiddleKick : AppResources.TechniqueLeftMiddleKick,
        "lead-high-kick" => leadIsLeft ? AppResources.TechniqueLeftHighKick : AppResources.TechniqueRightHighKick,
        "rear-high-kick" => leadIsLeft ? AppResources.TechniqueRightHighKick : AppResources.TechniqueLeftHighKick,
        "switch-kick" => AppResources.TechniqueSwitchKick,
        "lead-knee" => leadIsLeft ? AppResources.TechniqueLeftKnee : AppResources.TechniqueRightKnee,
        "rear-knee" => leadIsLeft ? AppResources.TechniqueRightKnee : AppResources.TechniqueLeftKnee,
        "lead-elbow" => leadIsLeft ? AppResources.TechniqueLeftElbow : AppResources.TechniqueRightElbow,
        "rear-elbow" => leadIsLeft ? AppResources.TechniqueRightElbow : AppResources.TechniqueLeftElbow,
        "downward-elbow" => AppResources.TechniqueDownwardElbow,
        "lead-back-fist" => leadIsLeft ? AppResources.TechniqueLeftBackFist : AppResources.TechniqueRightBackFist,
        "rear-back-fist" => leadIsLeft ? AppResources.TechniqueRightBackFist : AppResources.TechniqueLeftBackFist,
        "lead-back-kick" => leadIsLeft ? AppResources.TechniqueLeftBackKick : AppResources.TechniqueRightBackKick,
        "rear-back-kick" => leadIsLeft ? AppResources.TechniqueRightBackKick : AppResources.TechniqueLeftBackKick,
        "leg-swings" => AppResources.TechniqueLegSwings,
        "hip-flexor-stretch" => AppResources.TechniqueHipFlexorStretch,
        _ => MovementName(techniqueId),
    };

    /// <summary>The names that do not depend on a side: defences, footwork and exercises.</summary>
    private static string MovementName(string techniqueId) => techniqueId switch
    {
        "slip" => AppResources.TechniqueSlip,
        "duck" => AppResources.TechniqueDuck,
        "roll" => AppResources.TechniqueRoll,
        "lean-back" => AppResources.TechniqueLeanBack,
        "parry" => AppResources.TechniqueParry,
        "block-high" => AppResources.TechniqueBlockHigh,
        "block-body" => AppResources.TechniqueBlockBody,
        "check-kick" => AppResources.TechniqueCheckKick,
        "evade-low-kick" => AppResources.TechniqueLowKickEvade,
        "pivot" => AppResources.TechniquePivot,
        "sidestep" => AppResources.TechniqueSidestep,
        "sprawl" => AppResources.TechniqueSprawl,
        "pushup" => AppResources.TechniquePushup,
        "squat-jump" => AppResources.TechniqueSquatJump,
        "mountain-climber" => AppResources.TechniqueMountainClimber,
        "burpee" => AppResources.TechniqueBurpee,
        "light-bounce" => AppResources.TechniqueLightBounce,
        "arm-circles" => AppResources.TechniqueArmCircles,
        "jumping-jacks" => AppResources.TechniqueJumpingJacks,
        "hip-circles" => AppResources.TechniqueHipCircles,
        "high-knees" => AppResources.TechniqueHighKnees,
        "torso-twists" => AppResources.TechniqueTorsoTwists,
        "bodyweight-squats" => AppResources.TechniqueBodyweightSquats,
        "march-high-knees" => AppResources.TechniqueMarchHighKnees,
        "arm-swings" => AppResources.TechniqueArmSwings,
        "wrist-circles" => AppResources.TechniqueWristCircles,
        "knee-circles" => AppResources.TechniqueKneeCircles,
        "side-bends" => AppResources.TechniqueSideBends,
        "forward-lunges" => AppResources.TechniqueForwardLunges,
        "side-lunges" => AppResources.TechniqueSideLunges,
        "inchworms" => AppResources.TechniqueInchworms,
        "butt-kicks" => AppResources.TechniqueButtKicks,
        "side-shuffles" => AppResources.TechniqueSideShuffles,
        "imaginary-jump-rope" => AppResources.TechniqueImaginaryJumpRope,
        "neck-rolls" => AppResources.TechniqueNeckRolls,
        "shoulder-rolls" => AppResources.TechniqueShoulderRolls,
        "chest-stretch" => AppResources.TechniqueChestStretch,
        "upper-back-stretch" => AppResources.TechniqueUpperBackStretch,
        "standing-forward-fold" => AppResources.TechniqueStandingForwardFold,
        "wide-leg-fold" => AppResources.TechniqueWideLegFold,
        "plank" => AppResources.TechniquePlank,
        "cat-cow" => AppResources.TechniqueCatCow,
        "cobra-stretch" => AppResources.TechniqueCobraStretch,
        "childs-pose" => AppResources.TechniqueChildsPose,
        "butterfly-stretch" => AppResources.TechniqueButterflyStretch,
        "knees-to-chest" => AppResources.TechniqueKneesToChest,
        "deep-breathing" => AppResources.TechniqueDeepBreathing,
        _ => techniqueId,
    };
}
