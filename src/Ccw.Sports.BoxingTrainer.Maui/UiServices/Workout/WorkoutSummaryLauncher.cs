using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Navigation;

namespace Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;

/// <summary>
/// The single hand-off from every "See Summary" button to the workout summary page: it remembers the plan to describe and navigates to the page, which reads
/// <see cref="Pending"/> when it opens. It mirrors <see cref="WorkoutLaunchService"/> but is deliberately separate: showing a summary never changes the plan that
/// would be started, starts no session and plays no audio.
/// </summary>
public sealed class WorkoutSummaryLauncher(IAppNavigationService navigation)
{
    /// <summary>The plan the summary page should describe, or <see langword="null"/> before any request.</summary>
    public WorkoutPlan? Pending { get; private set; }

    /// <summary>Remembers the plan and opens the summary page.</summary>
    public Task ShowAsync(WorkoutPlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        Pending = plan;
        return navigation.NavigateToSummaryAsync();
    }
}
