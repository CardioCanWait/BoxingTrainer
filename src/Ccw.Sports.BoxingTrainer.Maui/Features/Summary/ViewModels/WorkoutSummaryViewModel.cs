using Ccw.Foundation.Logging.Abstractions;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Workouts;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Ccw.Sports.BoxingTrainer.Maui.Features.Summary.ViewModels;

/// <summary>
/// View model of the read-only workout summary page. When the page opens it takes the plan handed over via Shell query parameter <see cref="PlanQueryKey"/>, builds
/// the outline via <see cref="PureWorkoutOutline"/> and lets <see cref="WorkoutSummaryTexts"/> turn it into localized lines. It never starts a workout and plays no audio.
/// </summary>
public partial class WorkoutSummaryViewModel(WorkoutSummaryTexts texts, IAppLogger logger) : ObservableObject, IQueryAttributable
{
    /// <summary>Shell query parameter key for the workout plan to describe.</summary>
    public const string PlanQueryKey = "plan";

    private const string LogCategory = "Summary";

    private WorkoutPlan? _plan;

    [ObservableProperty]
    private bool hasSummary;

    [ObservableProperty]
    private string workoutTitle = string.Empty;

    [ObservableProperty]
    private string goalLine = string.Empty;

    [ObservableProperty]
    private string goalExplanation = string.Empty;

    [ObservableProperty]
    private string overview = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasGeneratedAtUtc))]
    private string generatedAtUtc = string.Empty;

    /// <summary>Whether template generation provenance is available for this workout summary.</summary>
    public bool HasGeneratedAtUtc => !string.IsNullOrEmpty(GeneratedAtUtc);

    [ObservableProperty]
    private IReadOnlyList<SummaryBlockView> blocks = [];

    void IQueryAttributable.ApplyQueryAttributes(IDictionary<string, object> query) =>
        _plan = query.TryGetValue(PlanQueryKey, out var value) && value is WorkoutPlan plan ? plan : null;

    [RelayCommand]
    private void Load()
    {
        var plan = _plan;
        if (plan is null)
        {
            logger.Warn(LogCategory, "The summary page opened without a workout to describe.");
            HasSummary = false;
            Blocks = [];
            return;
        }

        var view = texts.Create(PureWorkoutOutline.Create(plan));
        WorkoutTitle = texts.WorkoutTitle(plan);
        GoalLine = view.GoalLine;
        GoalExplanation = view.GoalExplanation;
        Overview = view.Overview;
        GeneratedAtUtc = texts.WorkoutGeneratedAt(plan.GeneratedAtUtc) ?? string.Empty;
        Blocks = view.Blocks;
        HasSummary = true;
    }
}
