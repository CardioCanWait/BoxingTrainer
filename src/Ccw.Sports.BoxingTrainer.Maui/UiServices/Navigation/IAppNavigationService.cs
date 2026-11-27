using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Customization;
using Ccw.Sports.BoxingTrainer.Maui.Features.StartWorkout.ViewModels;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;
namespace Ccw.Sports.BoxingTrainer.Maui.UiServices.Navigation;

/// <summary>
/// The app's navigation surface for view models and UI services: every target is a named route (or a message or flyout action) so nothing outside
/// <see cref="AppNavigationService"/> touches <c>Shell.Current</c>, and unit tests can substitute navigation instead of needing a running Shell.
/// </summary>
public interface IAppNavigationService
{
    /// <summary>Opens the developer console.</summary>
    Task NavigateToDevConsoleAsync();

    /// <summary>Opens the About &amp; Privacy page on its default Privacy tab.</summary>
    Task NavigateToAboutAsync();

    /// <summary>Opens the About &amp; Privacy page on its About tab, which lists the release notes of every version.</summary>
    Task NavigateToReleaseHistoryAsync();

    /// <summary>Opens the notification settings page.</summary>
    Task NavigateToNotificationsAsync();

    /// <summary>Opens the widgets page, where users pick, add and style the app's home-screen widgets.</summary>
    Task NavigateToWidgetsAsync();

    /// <summary>Opens the training settings page, where users choose their sports, how the coach calls moves and the coach voice.</summary>
    Task NavigateToTrainingSettingsAsync();

    /// <summary>Shows the pop-up that explains the six numbered punches over the current page.</summary>
    Task ShowPunchGuideAsync();

    /// <summary>Opens the customize-workout page, optionally prefilled from <paramref name="plan"/>.</summary>
    Task NavigateToCustomizeAsync(WorkoutPlan? plan = null);

    /// <summary>Shows the shared "Start Workout" pop-up (Start, Customize, See Summary) over the current page.</summary>
    Task ShowStartWorkoutSheetAsync(StartWorkoutSheetViewModel viewModel, PopupCloser closer);

    /// <summary>Opens the read-only workout summary page for <paramref name="plan"/>.</summary>
    Task NavigateToSummaryAsync(WorkoutPlan plan);

    /// <summary>Opens the active workout screen.</summary>
    Task NavigateToActiveWorkoutAsync();

    /// <summary>
    /// Replaces the finished workout screen with the post-workout survey about the recorded session <paramref name="historyEntryId"/>, so going back from the survey
    /// returns to where the workout was started.
    /// </summary>
    /// <param name="historyEntryId">The id of the recorded session the survey answers belong to.</param>
    Task NavigateToSurveyAsync(string historyEntryId);

    /// <summary>Goes back one page.</summary>
    Task NavigateBackAsync();

    /// <summary>Shows a one-button message over the current page.</summary>
    /// <param name="title">The message title.</param>
    /// <param name="message">The message text.</param>
    /// <param name="dismiss">The label of the dismiss button.</param>
    Task ShowMessageAsync(string title, string message, string dismiss);

    /// <summary>
    /// Shows the timer-style picker (one wheel for a number, or minutes and seconds wheels for a duration) in a modal sheet; returns the chosen value, or <see langword="null"/> when the
    /// user cancelled (or no UI exists yet).
    /// </summary>
    /// <param name="title">The sheet title.</param>
    /// <param name="spec">What the wheels offer.</param>
    /// <param name="current">The value the wheels start on.</param>
    Task<int?> PickValueAsync(string title, WheelPickerSpec spec, int current);

    /// <summary>Closes the navigation flyout drawer if open.</summary>
    void CloseFlyout();
}
