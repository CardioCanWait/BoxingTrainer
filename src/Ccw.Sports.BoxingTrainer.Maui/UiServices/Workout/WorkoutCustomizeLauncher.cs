using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Navigation;

namespace Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;

/// <summary>
/// The single hand-off from every "Customize" button to the customization screen: it remembers the workout the user tapped and opens the screen, which takes it once
/// with <see cref="Take"/> and opens prefilled from it. Opening the screen without a workout (the home screen's "Create custom workout" button) leaves nothing
/// pending, so the screen starts from the user's preference defaults as before.
/// </summary>
public sealed class WorkoutCustomizeLauncher(IAppNavigationService navigation)
{
    private WorkoutPlan? _pending;

    /// <summary>Remembers the workout and opens the customization screen prefilled from it.</summary>
    public Task OpenAsync(WorkoutPlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        _pending = plan;
        return navigation.NavigateToCustomizeAsync();
    }

    /// <summary>Returns the workout handed over for prefilling and forgets it, or <see langword="null"/> when none was handed over.</summary>
    public WorkoutPlan? Take()
    {
        var plan = _pending;
        _pending = null;
        return plan;
    }
}
