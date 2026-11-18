using Ccw.Foundation.Logging.Abstractions;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Maui.Features.StartWorkout.ViewModels;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Navigation;

namespace Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;

/// <summary>
/// The single entry point every list and card calls when a workout is tapped: it opens the shared "Start Workout" pop-up (Start, Customize, See Summary) for that workout through
/// <see cref="IAppNavigationService"/>. Keeping the call here means no list knows how the pop-up looks or what its buttons do, so all of them behave identically.
/// </summary>
public sealed class StartWorkoutSheetService(
    IAppNavigationService navigation,
    WorkoutLaunchService launcher,
    WorkoutCustomizeLauncher customizeLauncher,
    WorkoutSummaryLauncher summaryLauncher,
    IAppLogger logger)
{
    /// <summary>Opens the pop-up for a workout.</summary>
    /// <param name="title">The localized workout title shown at the top.</param>
    /// <param name="subtitle">The localized summary line shown under the title.</param>
    /// <param name="plan">The workout the three actions work on.</param>
    public Task ShowAsync(string title, string subtitle, WorkoutPlan plan)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentNullException.ThrowIfNull(subtitle);
        ArgumentNullException.ThrowIfNull(plan);
        var closer = new PopupCloser();
        return navigation.ShowStartWorkoutSheetAsync(new StartWorkoutSheetViewModel(title, subtitle, plan, launcher, customizeLauncher, summaryLauncher, closer, logger), closer);
    }
}
