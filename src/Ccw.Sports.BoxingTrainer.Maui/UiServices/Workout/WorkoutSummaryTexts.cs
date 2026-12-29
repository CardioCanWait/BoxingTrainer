using System.Globalization;
using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Execution;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Language;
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
    private const string RepetitionSeparator = " ";

    /// <summary>The localized title of a workout for its summary page.</summary>
    public string WorkoutTitle(WorkoutPlan plan) => workoutTexts.AuthoredWorkoutName(plan);

    /// <summary>Builds the page texts for an outline.</summary>
    public WorkoutSummaryView Create(WorkoutOutline outline)
    {
        ArgumentNullException.ThrowIfNull(outline);
        var overview = workoutTexts.Summary(outline.RoundCount, PureWorkoutSplit.Of(outline));
        return new WorkoutSummaryView(
            Format(AppResources.SummaryGoalFormat, workoutTexts.ObjectiveName(outline.Goal)),
            GoalExplanation(outline.Goal),
            overview,
            [.. outline.Blocks.Select(block => CreateBlock(block, outline.Goal))]);
    }

    /// <summary>The localized one-sentence explanation of what a training goal means.</summary>
    public string GoalExplanation(WorkoutObjective goal) => workoutTexts.FocusDescription(goal);

    /// <summary>The localized name of a technique (see <see cref="WorkoutTexts.TechniqueName"/>).</summary>
    public string TechniqueName(string techniqueId) => workoutTexts.TechniqueName(techniqueId);

    /// <summary>Formats the optional template generation timestamp in the selected UI language.</summary>
    public string? WorkoutGeneratedAt(DateTimeOffset? generatedAtUtc) => generatedAtUtc is { } timestamp
        ? Format(AppResources.WorkoutGeneratedAtFormat, timestamp.ToUniversalTime().ToString("yyyy-MM-dd HH:mm 'UTC'", CultureInfo.InvariantCulture))
        : null;

    private SummaryBlockView CreateBlock(OutlineBlock block, WorkoutObjective goal)
    {
        var title = string.Join(Separator, BlockName(block), PureActiveWorkoutDisplay.FormatClock(block.Duration));
        var focus = block.Kind == WorkoutBlockKind.Round && block.Focus != goal
            ? Format(AppResources.SummaryFocusFormat, workoutTexts.ObjectiveName(block.Focus))
            : null;
        var intervals = block.Intervals is { } schedule
            ? PurePluralFormat.Format(
                Culture,
                AppResources.SummaryIntervalsFormat,
                PureActiveWorkoutDisplay.FormatClock(schedule.WorkDuration),
                PureActiveWorkoutDisplay.FormatClock(schedule.RestDuration),
                schedule.Repetitions)
            : null;
        var rest = block.RestAfter > TimeSpan.Zero
            ? Format(AppResources.SummaryRestFormat, PureActiveWorkoutDisplay.FormatClock(block.RestAfter))
            : null;
        return new SummaryBlockView(title, focus, intervals, CreateDrills(block.Drills), rest);
    }

    private string BlockName(OutlineBlock block) => block.Kind switch
    {
        WorkoutBlockKind.WarmUp => AppResources.ActiveWorkoutPhaseWarmUp,
        WorkoutBlockKind.CoolDown => AppResources.ActiveWorkoutPhaseCoolDown,
        _ => Format(AppResources.SummaryRoundFormat, block.RoundNumber ?? 0),
    };

    /// <summary>Creates one readable entry per visible drill while preserving combination boundaries from the original sequence.</summary>
    private IReadOnlyList<SummaryDrillView> CreateDrills(IReadOnlyList<OutlineDrill> drills)
    {
        var views = new List<SummaryDrillView>();
        foreach (var drill in drills.Where(HasKnownTechniques))
        {
            views.Add(CreateDrill(drill));
        }

        return views;
    }

    private static bool HasKnownTechniques(OutlineDrill drill) =>
        drill.Techniques.Any(technique => TechniqueCatalog.Default.Contains(technique.TechniqueId));

    private SummaryDrillView CreateDrill(OutlineDrill drill)
    {
        var description = drill.Mode switch
        {
            DrillExecutionMode.IndividualCommands => Format(AppResources.SummaryDrillIndividual, SecondsText(drill.CommandInterval)),
            DrillExecutionMode.ContinuousSequence => AppResources.SummaryDrillContinuous,
            DrillExecutionMode.CoachPacedRepetition => Format(AppResources.SummaryDrillCoachPaced, SecondsText(drill.RepeatInterval ?? drill.CommandInterval)),
            DrillExecutionMode.TimedSelfPacedRepetition => Format(AppResources.SummaryDrillSelfPaced, PureActiveWorkoutDisplay.FormatClock(drill.Duration)),
            DrillExecutionMode.Conditioning => Format(AppResources.SummaryDrillConditioning, PureActiveWorkoutDisplay.FormatClock(drill.Duration)),
            DrillExecutionMode.CalledCombination when !drill.IsFinisher => string.Empty,
            DrillExecutionMode.CalledCombination => Format(AppResources.SummaryDrillRepeated, PureActiveWorkoutDisplay.FormatClock(drill.Duration)),
            _ => throw new ArgumentOutOfRangeException(nameof(drill), drill.Mode, "Unknown drill mode."),
        };
        var techniqueIds = drill.Techniques
            .Where(technique => TechniqueCatalog.Default.Contains(technique.TechniqueId))
            .Select(technique => technique.TechniqueId)
            .ToArray();
        var techniques = string.Join(TechniqueSeparator, workoutTexts.TechniqueNames(techniqueIds));
        if (drill.Mode == DrillExecutionMode.CalledCombination && !drill.IsFinisher && drill.RepetitionCount > 1)
        {
            techniques = string.Concat(techniques, RepetitionSeparator, Format(AppResources.SummaryRepetitionCount, drill.RepetitionCount));
        }

        return new SummaryDrillView(techniques, description, drill.IsFinisher ? AppResources.SummaryFinisher : null);
    }

    private static string SecondsText(TimeSpan duration) =>
        Format(AppResources.SummarySeconds, PureWorkoutSummary.Seconds(duration).ToString("0.#", Culture));

    private static CultureInfo Culture => AppResources.Culture ?? CultureInfo.CurrentUICulture;

    private static string Format(string format, params object[] arguments) => string.Format(Culture, format, arguments);
}
