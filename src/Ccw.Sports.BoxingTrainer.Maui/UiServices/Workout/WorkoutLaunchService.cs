using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Navigation;

namespace Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;

/// <summary>
/// The single hand-off from every "start" button (home card, templates, curated, favorites, history, customization) to the workout screen: it remembers the plan
/// to run and navigates to the active-workout destination, which reads <see cref="Pending"/> when it opens. Keeping the hand-off here means no list or card
/// knows how the workout screen works, so that screen can change without touching them.
/// </summary>
public sealed class WorkoutLaunchService(IAppNavigationService navigation)
{
    /// <summary>The plan that the workout screen should run next, or <see langword="null"/> before any start.</summary>
    public WorkoutPlan? Pending { get; private set; }

    /// <summary>Remembers the plan as the one to run next without opening anything (the screen that is already open picks it up).</summary>
    public void Prepare(WorkoutPlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        Pending = plan;
    }

    /// <summary>Remembers the plan and opens the workout screen.</summary>
    public Task StartAsync(WorkoutPlan plan)
    {
        Prepare(plan);
        return navigation.NavigateToActiveWorkoutAsync();
    }
}
