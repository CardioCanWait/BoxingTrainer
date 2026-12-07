using System.Globalization;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services;
using Ccw.Sports.BoxingTrainer.Domain.Audio;
using Ccw.Sports.BoxingTrainer.Domain.Recommendations;
using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Catalog;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Favorites;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Language;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Techniques;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Workouts;

namespace Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;

/// <summary>
/// Turns workout domain values (objectives, recommendation reasons, plans) into the localized texts the screens show. It reads <see cref="AppResources"/> on
/// every call so the texts follow the language chosen at runtime, and keeps that lookup out of the view models, which only assign the results.
/// Technique names say left and right according to the user's stance, read from <see cref="FighterStanceService"/> (orthodox without one).
/// </summary>
public sealed class WorkoutTexts(FighterStanceService? fighterStance = null)
{
    /// <summary>The user's saved stance, by which technique names say left and right.</summary>
    public FighterStance Stance => fighterStance?.Handle(new GetFighterStanceQuery()) ?? FighterStance.Orthodox;

    /// <summary>The localized name of a training objective.</summary>
    public string ObjectiveName(WorkoutObjective objective) => objective switch
    {
        WorkoutObjective.Technique => AppResources.ObjectiveTechnique,
        WorkoutObjective.Coordination => AppResources.ObjectiveCoordination,
        WorkoutObjective.SpeedAndExplosiveness => AppResources.ObjectiveSpeed,
        WorkoutObjective.Power => AppResources.ObjectivePower,
        WorkoutObjective.AerobicConditioning => AppResources.ObjectiveAerobic,
        WorkoutObjective.HighIntensityConditioning => AppResources.ObjectiveHighIntensity,
        WorkoutObjective.FightOriented => AppResources.ObjectiveFight,
        WorkoutObjective.MixedConditioning => AppResources.ObjectiveMixed,
        _ => throw new ArgumentOutOfRangeException(nameof(objective), objective, "Unknown objective."),
    };

    /// <summary>The localized one-line explanation of why a workout is recommended.</summary>
    public string ReasonText(RecommendationReason reason) => reason switch
    {
        RecommendationReason.FirstSession => AppResources.ReasonFirstSession,
        RecommendationReason.NotTrainedYet => AppResources.ReasonNotTrainedYet,
        RecommendationReason.LongestSinceTrained => AppResources.ReasonLongestSinceTrained,
        _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, "Unknown reason."),
    };

    /// <summary>
    /// The localized summary line of a plan, for example "4 rounds · 15 min". The length is that of the plan as it would run, so a stored warm-up or cool-down with
    /// strikes counts with its replacement (<see cref="PureCalmBlocks"/>).
    /// </summary>
    public string Summary(WorkoutPlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        return Summary(plan.Rounds.Length, PureWorkoutSummary.Minutes(PureCalmBlocks.Preview(plan)));
    }

    /// <summary>The localized summary line for a given number of rounds and total minutes.</summary>
    public string Summary(int rounds, int minutes) =>
        PurePluralFormat.Format(AppResources.Culture ?? CultureInfo.CurrentUICulture, AppResources.WorkoutSummaryFormat, rounds, minutes);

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
    /// The localized names of one combination's techniques, in order, used by the workout summary and by the active workout screen. A stance switch
    /// inside the combination exchanges left and right for the moves after it.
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
        string[] ids = [.. drill.Techniques.Select(technique => technique.TechniqueId)];
        var names = TechniqueNames(ids, stance);
        return [.. ids.Select((id, index) => cueStyle == TechniqueCueStyle.Numbers && PureSpokenTechniques.NumberFor(id) is { } number
            ? number.ToString(AppResources.Culture ?? CultureInfo.CurrentUICulture)
            : names[index])];
    }

    /// <summary>The localized title of a home goal card.</summary>
    public string GoalTitle(WorkoutObjective objective) => objective switch
    {
        WorkoutObjective.HighIntensityConditioning => AppResources.HomeGoalHighIntensityTitle,
        WorkoutObjective.AerobicConditioning => AppResources.HomeGoalOxygenTitle,
        _ => ObjectiveName(objective),
    };

    /// <summary>The localized one-line description of a home goal card.</summary>
    public string GoalDescription(WorkoutObjective objective) => objective switch
    {
        WorkoutObjective.Technique => AppResources.HomeGoalTechniqueDescription,
        WorkoutObjective.Coordination => AppResources.HomeGoalCoordinationDescription,
        WorkoutObjective.HighIntensityConditioning => AppResources.HomeGoalHighIntensityDescription,
        WorkoutObjective.AerobicConditioning => AppResources.HomeGoalOxygenDescription,
        _ => ObjectiveName(objective),
    };

    /// <summary>The picture file of a home goal card.</summary>
    public static string GoalImage(WorkoutObjective objective) => objective switch
    {
        WorkoutObjective.Technique => "goal_technique.jpg",
        WorkoutObjective.Coordination => "goal_coordination.jpg",
        WorkoutObjective.HighIntensityConditioning or WorkoutObjective.Power or WorkoutObjective.SpeedAndExplosiveness => "goal_high_intensity.jpg",
        WorkoutObjective.AerobicConditioning or WorkoutObjective.MixedConditioning => "goal_oxygen.jpg",
        WorkoutObjective.FightOriented => "boxing_hero.jpg",
        _ => throw new ArgumentOutOfRangeException(nameof(objective), objective, "Unknown workout objective."),
    };

    /// <summary>Builds the home goal card for a goal workout.</summary>
    public GoalCard CreateGoalCard(WorkoutObjective objective, WorkoutPlan plan, int position) =>
        new(GoalTitle(objective), GoalDescription(objective), SportSummary(plan), GoalImage(objective), plan, position);

    /// <summary>Builds a localized compact card for a curated workout or template proposal.</summary>
    public GoalCard CreateProposalCard(WorkoutPlan plan, int position)
    {
        ArgumentNullException.ThrowIfNull(plan);
        var template = PureWorkoutTemplateCatalog.Find(plan.TemplateId);
        var title = template is null ? ObjectiveName(plan.Objective) : TemplateName(template.Id);
        var description = template is null ? ProposalDescription(plan.Objective) : TemplateDescription(template.Id);
        return new GoalCard(title, description, SportSummary(plan), GoalImage(plan.Objective), plan, position);
    }

    /// <summary>A card entry titled by the plan's objective, naming its sport.</summary>
    public WorkoutCard CreateCard(WorkoutPlan plan) => new(ObjectiveName(plan.Objective), SportSummary(plan), plan);

    /// <summary>Builds the localized hero card for a curated workout or template proposal.</summary>
    public WorkoutCard CreateProposalHeroCard(WorkoutPlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        var template = PureWorkoutTemplateCatalog.Find(plan.TemplateId);
        var title = template is null ? ObjectiveName(plan.Objective) : TemplateName(template.Id);
        return new WorkoutCard(title, SportSummary(plan), plan);
    }

    /// <summary>The localized heading of a template group.</summary>
    public string GroupName(TemplateGroup group) => group switch
    {
        TemplateGroup.Technique => AppResources.GroupTechnique,
        TemplateGroup.Speed => AppResources.GroupSpeed,
        TemplateGroup.Conditioning => AppResources.GroupConditioning,
        TemplateGroup.Fighting => AppResources.GroupFighting,
        _ => throw new ArgumentOutOfRangeException(nameof(group), group, "Unknown group."),
    };

    /// <summary>Builds the catalog sections (heading plus localized entries) from the templates grouped by <see cref="TemplateGroup"/>.</summary>
    public IReadOnlyList<TemplateSection> CreateTemplateSections(IEnumerable<IGrouping<TemplateGroup, WorkoutTemplate>> groups)
    {
        ArgumentNullException.ThrowIfNull(groups);
        return [.. groups.Select(g => new TemplateSection(GroupName(g.Key), g.Select(CreateTemplateEntry)))];
    }

    /// <summary>Builds list rows for curated workouts, naming each one's sport; a plan found in <paramref name="favorites"/> gets that favorite's id so its star shows as set.</summary>
    public IReadOnlyList<WorkoutRow> CreateRows(IEnumerable<WorkoutPlan> plans, IReadOnlyList<FavoriteWorkout> favorites)
    {
        ArgumentNullException.ThrowIfNull(plans);
        ArgumentNullException.ThrowIfNull(favorites);
        return [.. plans.Select(p => new WorkoutRow(ObjectiveName(p.Objective), SportSummary(p), p, PureFavoriteMatch.FavoriteIdFor(favorites, p)))];
    }

    /// <summary>Builds list rows for saved favorites, titled by the favorite's own name when it has one.</summary>
    public IReadOnlyList<WorkoutRow> CreateFavoriteRows(IEnumerable<FavoriteWorkout> favorites)
    {
        ArgumentNullException.ThrowIfNull(favorites);
        return [.. favorites.Select(f => new WorkoutRow(f.Name ?? ObjectiveName(f.Plan.Objective), Summary(f.Plan), f.Plan, f.Id))];
    }

    /// <summary>Builds the history list rows.</summary>
    public IReadOnlyList<HistoryRow> CreateHistoryRows(IEnumerable<WorkoutHistoryEntry> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);
        var culture = AppResources.Culture ?? CultureInfo.CurrentUICulture;
        return [.. entries.Select(e => new HistoryRow(
            ObjectiveName(e.Objective),
            string.Format(culture, AppResources.HistoryEntryFormat, e.CompletedAt.ToLocalTime().ToString("d", culture), PureWorkoutSummary.Minutes(e.Duration)),
            e.Status == WorkoutCompletionStatus.Completed ? AppResources.HistoryStatusCompleted : AppResources.HistoryStatusEndedEarly))];
    }

    private TemplateEntry CreateTemplateEntry(WorkoutTemplate template) => new(
        template.Id,
        TemplateName(template.Id),
        TemplateDescription(template.Id),
        Summary(template.RoundCount, PureWorkoutSummary.Minutes(template.RoundDuration * template.RoundCount)));

    private static string TemplateName(string id) => id switch
    {
        "technique-basics" => AppResources.TemplateTechniqueBasicsName,
        "coordination-flow" => AppResources.TemplateCoordinationFlowName,
        "power-rounds" => AppResources.TemplatePowerRoundsName,
        "aerobic-base" => AppResources.TemplateAerobicBaseName,
        "interval-burner" => AppResources.TemplateIntervalBurnerName,
        "fight-simulation" => AppResources.TemplateFightSimulationName,
        _ => throw new ArgumentOutOfRangeException(nameof(id), id, "Unknown template."),
    };

    private static string TemplateDescription(string id) => id switch
    {
        "technique-basics" => AppResources.TemplateTechniqueBasicsDescription,
        "coordination-flow" => AppResources.TemplateCoordinationFlowDescription,
        "power-rounds" => AppResources.TemplatePowerRoundsDescription,
        "aerobic-base" => AppResources.TemplateAerobicBaseDescription,
        "interval-burner" => AppResources.TemplateIntervalBurnerDescription,
        "fight-simulation" => AppResources.TemplateFightSimulationDescription,
        _ => throw new ArgumentOutOfRangeException(nameof(id), id, "Unknown template."),
    };

    private string ProposalDescription(WorkoutObjective objective) => objective switch
    {
        WorkoutObjective.Power => AppResources.TemplatePowerRoundsDescription,
        WorkoutObjective.FightOriented => AppResources.TemplateFightSimulationDescription,
        WorkoutObjective.SpeedAndExplosiveness or WorkoutObjective.MixedConditioning => string.Empty,
        _ => GoalDescription(objective),
    };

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
        "slip" => AppResources.TechniqueSlip,
        "duck" => AppResources.TechniqueDuck,
        "roll" => AppResources.TechniqueRoll,
        "lean-back" => AppResources.TechniqueLeanBack,
        "parry" => AppResources.TechniqueParry,
        "block-high" => AppResources.TechniqueBlockHigh,
        "block-body" => AppResources.TechniqueBlockBody,
        "check-kick" => AppResources.TechniqueCheckKick,
        "evade-low-kick" => AppResources.TechniqueLowKickEvade,
        "step-back" => AppResources.TechniqueStepBack,
        "step-forward" => AppResources.TechniqueStepForward,
        "pivot" => AppResources.TechniquePivot,
        "sidestep" => AppResources.TechniqueSidestep,
        "switch-stance" => AppResources.TechniqueSwitchStance,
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
