using System.Globalization;
using Ccw.Sports.BoxingTrainer.Domain.Recommendations;
using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Catalog;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Favorites;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Workouts;

namespace Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;

/// <summary>
/// Turns workout domain values (objectives, recommendation reasons, plans) into the localized texts the screens show. It reads <see cref="AppResources"/> on
/// every call so the texts follow the language chosen at runtime, and keeps that lookup out of the view models, which only assign the results.
/// </summary>
public sealed class WorkoutTexts
{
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

    /// <summary>The localized summary line of a plan, for example "4 rounds · 15 min".</summary>
    public string Summary(WorkoutPlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        return string.Format(AppResources.Culture ?? CultureInfo.CurrentUICulture, AppResources.WorkoutSummaryFormat, plan.Rounds.Length, PureWorkoutSummary.Minutes(plan));
    }

    /// <summary>The localized summary line for a given number of rounds and total minutes.</summary>
    public string Summary(int rounds, int minutes) =>
        string.Format(AppResources.Culture ?? CultureInfo.CurrentUICulture, AppResources.WorkoutSummaryFormat, rounds, minutes);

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

    /// <summary>The hint of the tap-to-edit dialog, for example "Between 0:30 and 10:00, in steps of 0:10".</summary>
    public string EditHint(string min, string max, string step) => string.Format(AppResources.Culture ?? CultureInfo.CurrentUICulture, AppResources.CustomizeEditHintFormat, min, max, step);

    /// <summary>The message shown when the typed text is not a value, for example "Enter a value between 1 and 12".</summary>
    public string EditInvalid(string min, string max) => string.Format(AppResources.Culture ?? CultureInfo.CurrentUICulture, AppResources.CustomizeEditInvalidFormat, min, max);

    /// <summary>The localized label of the rest stepper, for example "Rest: 60 s".</summary>
    public string RestLabel(int seconds) => string.Format(AppResources.Culture ?? CultureInfo.CurrentUICulture, AppResources.CustomizeRestFormat, seconds);

    /// <summary>The localized name of a technique, used by the workout summary and by the active workout screen; an unknown key is shown as it is rather than hiding part of a combination.</summary>
    public string TechniqueName(string techniqueId) => techniqueId switch
    {
        "jab" => AppResources.TechniqueJab,
        "cross" => AppResources.TechniqueCross,
        "lead-hook" => AppResources.TechniqueLeadHook,
        "rear-hook" => AppResources.TechniqueRearHook,
        "lead-uppercut" => AppResources.TechniqueLeadUppercut,
        "rear-uppercut" => AppResources.TechniqueRearUppercut,
        "body-jab" => AppResources.TechniqueBodyJab,
        "body-cross" => AppResources.TechniqueBodyCross,
        "lead-body-hook" => AppResources.TechniqueLeadBodyHook,
        "rear-body-hook" => AppResources.TechniqueRearBodyHook,
        "lead-teep" => AppResources.TechniqueLeadTeep,
        "rear-teep" => AppResources.TechniqueRearTeep,
        "lead-low-kick" => AppResources.TechniqueLeadLowKick,
        "rear-low-kick" => AppResources.TechniqueRearLowKick,
        "lead-middle-kick" => AppResources.TechniqueLeadMiddleKick,
        "rear-middle-kick" => AppResources.TechniqueRearMiddleKick,
        "lead-high-kick" => AppResources.TechniqueLeadHighKick,
        "rear-high-kick" => AppResources.TechniqueRearHighKick,
        "switch-kick" => AppResources.TechniqueSwitchKick,
        "lead-knee" => AppResources.TechniqueLeadKnee,
        "rear-knee" => AppResources.TechniqueRearKnee,
        "lead-elbow" => AppResources.TechniqueLeadElbow,
        "rear-elbow" => AppResources.TechniqueRearElbow,
        "downward-elbow" => AppResources.TechniqueDownwardElbow,
        "slip" => AppResources.TechniqueSlip,
        "duck" => AppResources.TechniqueDuck,
        "roll" => AppResources.TechniqueRoll,
        "lean-back" => AppResources.TechniqueLeanBack,
        "parry" => AppResources.TechniqueParry,
        "block-high" => AppResources.TechniqueBlockHigh,
        "block-body" => AppResources.TechniqueBlockBody,
        "check-kick" => AppResources.TechniqueCheckKick,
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
        _ => techniqueId,
    };

    /// <summary>The combination of a drill as one localized line, for example "Przedni prosty – Tylny prosty".</summary>
    public string ComboText(DrillPlan drill)
    {
        ArgumentNullException.ThrowIfNull(drill);
        return string.Join(" – ", drill.Techniques.Select(technique => TechniqueName(technique.TechniqueId)));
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
        _ => throw new ArgumentOutOfRangeException(nameof(objective), objective, "There is no home goal card for this objective."),
    };

    /// <summary>The picture file of a home goal card.</summary>
    public static string GoalImage(WorkoutObjective objective) => objective switch
    {
        WorkoutObjective.Technique => "goal_technique.jpg",
        WorkoutObjective.Coordination => "goal_coordination.jpg",
        WorkoutObjective.HighIntensityConditioning => "goal_high_intensity.jpg",
        WorkoutObjective.AerobicConditioning => "goal_oxygen.jpg",
        _ => throw new ArgumentOutOfRangeException(nameof(objective), objective, "There is no home goal card for this objective."),
    };

    /// <summary>Builds the home goal card for a goal workout.</summary>
    public GoalCard CreateGoalCard(WorkoutObjective objective, WorkoutPlan plan) =>
        new(GoalTitle(objective), GoalDescription(objective), Summary(plan), GoalImage(objective), plan);

    /// <summary>A card entry titled by the plan's objective.</summary>
    public WorkoutCard CreateCard(WorkoutPlan plan) => new(ObjectiveName(plan.Objective), Summary(plan), plan);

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

    /// <summary>Builds list rows for workouts; a plan found in <paramref name="favorites"/> gets that favorite's id so its star shows as set.</summary>
    public IReadOnlyList<WorkoutRow> CreateRows(IEnumerable<WorkoutPlan> plans, IReadOnlyList<FavoriteWorkout> favorites)
    {
        ArgumentNullException.ThrowIfNull(plans);
        ArgumentNullException.ThrowIfNull(favorites);
        return [.. plans.Select(p => new WorkoutRow(ObjectiveName(p.Objective), Summary(p), p, PureFavoriteMatch.FavoriteIdFor(favorites, p)))];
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
        string.Format(AppResources.Culture ?? CultureInfo.CurrentUICulture, AppResources.WorkoutSummaryFormat, template.RoundCount, PureWorkoutSummary.Minutes(template.RoundDuration * template.RoundCount)));

    private static string TemplateName(string id) => id switch
    {
        "technique-basics" => AppResources.TemplateTechniqueBasicsName,
        "technique-combinations" => AppResources.TemplateTechniqueCombinationsName,
        "coordination-flow" => AppResources.TemplateCoordinationFlowName,
        "speed-hands" => AppResources.TemplateSpeedHandsName,
        "power-rounds" => AppResources.TemplatePowerRoundsName,
        "aerobic-base" => AppResources.TemplateAerobicBaseName,
        "interval-burner" => AppResources.TemplateIntervalBurnerName,
        "mixed-conditioning" => AppResources.TemplateMixedConditioningName,
        "fight-simulation" => AppResources.TemplateFightSimulationName,
        _ => throw new ArgumentOutOfRangeException(nameof(id), id, "Unknown template."),
    };

    private static string TemplateDescription(string id) => id switch
    {
        "technique-basics" => AppResources.TemplateTechniqueBasicsDescription,
        "technique-combinations" => AppResources.TemplateTechniqueCombinationsDescription,
        "coordination-flow" => AppResources.TemplateCoordinationFlowDescription,
        "speed-hands" => AppResources.TemplateSpeedHandsDescription,
        "power-rounds" => AppResources.TemplatePowerRoundsDescription,
        "aerobic-base" => AppResources.TemplateAerobicBaseDescription,
        "interval-burner" => AppResources.TemplateIntervalBurnerDescription,
        "mixed-conditioning" => AppResources.TemplateMixedConditioningDescription,
        "fight-simulation" => AppResources.TemplateFightSimulationDescription,
        _ => throw new ArgumentOutOfRangeException(nameof(id), id, "Unknown template."),
    };
}
