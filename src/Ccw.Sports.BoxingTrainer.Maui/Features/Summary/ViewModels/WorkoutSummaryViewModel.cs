using Ccw.Foundation.Logging.Abstractions;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Workouts;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Ccw.Sports.BoxingTrainer.Maui.Features.Summary.ViewModels;

/// <summary>
/// View model of the read-only workout summary page. When the page opens it takes the plan handed over by <see cref="WorkoutSummaryLauncher"/>, builds
/// the outline via <see cref="PureWorkoutOutline"/> and lets <see cref="WorkoutSummaryTexts"/> turn it into localized lines. It never starts a workout and plays no audio.
/// </summary>
public partial class WorkoutSummaryViewModel(WorkoutSummaryLauncher launcher, WorkoutSummaryTexts texts, IAppLogger logger) : ObservableObject
{
    private const string LogCategory = "Summary";

    [ObservableProperty]
    private bool hasSummary;

    [ObservableProperty]
    private string goalLine = string.Empty;

    [ObservableProperty]
    private string goalExplanation = string.Empty;

    [ObservableProperty]
    private string overview = string.Empty;

    [ObservableProperty]
    private IReadOnlyList<SummaryBlockView> blocks = [];

    [RelayCommand]
    private void Load()
    {
        var plan = launcher.Pending;
        if (plan is null)
        {
            logger.Warn(LogCategory, "The summary page opened without a workout to describe.");
            HasSummary = false;
            Blocks = [];
            return;
        }

        var view = texts.Create(PureWorkoutOutline.Create(plan));
        GoalLine = view.GoalLine;
        GoalExplanation = view.GoalExplanation;
        Overview = view.Overview;
        Blocks = view.Blocks;
        HasSummary = true;
    }
}
