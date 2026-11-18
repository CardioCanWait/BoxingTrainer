using System.Globalization;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Execution;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Workouts;

namespace Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;

/// <summary>
/// Turns the string-free <see cref="WorkoutOutline"/> into the localized texts of the summary page: the goal and what it means, each block with its length, the
/// combinations by their localized technique names, how each drill is delivered and every break. It reads <see cref="AppResources"/> on every call so the texts follow the
/// language chosen at runtime, and reuses <see cref="WorkoutTexts"/> for objective names so a goal reads the same everywhere in the app.
/// </summary>
public sealed class WorkoutSummaryTexts(WorkoutTexts workoutTexts)
{
    private const string Separator = " · ";
    private const string TechniqueSeparator = " – ";

    /// <summary>Builds the page texts for an outline.</summary>
    public WorkoutSummaryView Create(WorkoutOutline outline)
    {
        ArgumentNullException.ThrowIfNull(outline);
        var minutes = PureWorkoutSummary.Minutes(outline.TotalDuration);
        var overview = string.Join(Separator, ModeName(outline.TrainingMode), workoutTexts.Summary(outline.RoundCount, minutes));
        return new WorkoutSummaryView(
            Format(AppResources.SummaryGoalFormat, workoutTexts.ObjectiveName(outline.Goal)),
            GoalExplanation(outline.Goal),
            overview,
            [.. outline.Blocks.Select(block => CreateBlock(block, outline.Goal))]);
    }

    /// <summary>The localized one-sentence explanation of what a training goal means.</summary>
    public string GoalExplanation(WorkoutObjective goal) => goal switch
    {
        WorkoutObjective.Technique => AppResources.GoalExplainTechnique,
        WorkoutObjective.Coordination => AppResources.GoalExplainCoordination,
        WorkoutObjective.SpeedAndExplosiveness => AppResources.GoalExplainSpeed,
        WorkoutObjective.Power => AppResources.GoalExplainPower,
        WorkoutObjective.AerobicConditioning => AppResources.GoalExplainAerobic,
        WorkoutObjective.HighIntensityConditioning => AppResources.GoalExplainHighIntensity,
        WorkoutObjective.FightOriented => AppResources.GoalExplainFight,
        WorkoutObjective.MixedConditioning => AppResources.GoalExplainMixed,
        _ => throw new ArgumentOutOfRangeException(nameof(goal), goal, "Unknown objective."),
    };

    /// <summary>The localized name of a technique; an unknown key is shown as it is rather than hiding part of a combination.</summary>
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

    private SummaryBlockView CreateBlock(OutlineBlock block, WorkoutObjective goal)
    {
        var title = string.Join(Separator, BlockName(block), PureActiveWorkoutDisplay.FormatClock(block.Duration));
        var focus = block.Kind == WorkoutBlockKind.Round && block.Focus != goal
            ? Format(AppResources.SummaryFocusFormat, workoutTexts.ObjectiveName(block.Focus))
            : null;
        var intervals = block.Intervals is { } schedule
            ? Format(
                AppResources.SummaryIntervalsFormat,
                PureActiveWorkoutDisplay.FormatClock(schedule.WorkDuration),
                PureActiveWorkoutDisplay.FormatClock(schedule.RestDuration),
                schedule.Repetitions)
            : null;
        var rest = block.RestAfter > TimeSpan.Zero
            ? Format(AppResources.SummaryRestFormat, PureActiveWorkoutDisplay.FormatClock(block.RestAfter))
            : null;
        return new SummaryBlockView(title, focus, intervals, [.. block.Drills.Select(CreateDrill)], rest);
    }

    private string BlockName(OutlineBlock block) => block.Kind switch
    {
        WorkoutBlockKind.WarmUp => AppResources.ActiveWorkoutPhaseWarmUp,
        WorkoutBlockKind.CoolDown => AppResources.ActiveWorkoutPhaseCoolDown,
        _ => Format(AppResources.SummaryRoundFormat, block.RoundNumber ?? 0),
    };

    private SummaryDrillView CreateDrill(OutlineDrill drill)
    {
        var description = drill.Mode switch
        {
            DrillExecutionMode.IndividualCommands => Format(AppResources.SummaryDrillIndividual, SecondsText(drill.CommandInterval)),
            DrillExecutionMode.ContinuousSequence => AppResources.SummaryDrillContinuous,
            DrillExecutionMode.CoachPacedRepetition => Format(AppResources.SummaryDrillCoachPaced, SecondsText(drill.RepeatInterval ?? drill.CommandInterval)),
            DrillExecutionMode.TimedSelfPacedRepetition => Format(AppResources.SummaryDrillSelfPaced, PureActiveWorkoutDisplay.FormatClock(drill.Duration)),
            DrillExecutionMode.Conditioning => Format(AppResources.SummaryDrillConditioning, PureActiveWorkoutDisplay.FormatClock(drill.Duration)),
            _ => throw new ArgumentOutOfRangeException(nameof(drill), drill.Mode, "Unknown drill mode."),
        };
        var techniques = string.Join(TechniqueSeparator, drill.Techniques.Select(t => TechniqueName(t.TechniqueId)));
        return new SummaryDrillView(techniques, description, drill.IsFinisher ? AppResources.SummaryFinisher : null);
    }

    private static string ModeName(TrainingMode mode) => mode switch
    {
        TrainingMode.HeavyBag => AppResources.CustomizeHeavyBag,
        TrainingMode.Shadowboxing => AppResources.CustomizeShadowboxing,
        _ => throw new ArgumentOutOfRangeException(nameof(mode), mode, "Unknown training mode."),
    };

    private static string SecondsText(TimeSpan duration) =>
        Format(AppResources.SummarySeconds, PureSummaryTiming.Seconds(duration).ToString("0.#", Culture));

    private static CultureInfo Culture => AppResources.Culture ?? CultureInfo.CurrentUICulture;

    private static string Format(string format, params object[] arguments) => string.Format(Culture, format, arguments);
}
