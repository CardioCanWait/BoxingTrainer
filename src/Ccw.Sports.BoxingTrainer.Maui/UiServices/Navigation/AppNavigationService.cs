using Ccw.Sports.BoxingTrainer.Maui.Features.About.ViewModels;
using Ccw.Foundation.DevConsole;

namespace Ccw.Sports.BoxingTrainer.Maui.UiServices.Navigation;

/// <summary>
/// Exists so that ViewModels and services never reference Shell.Current directly —
/// all navigation targets are expressed as named routes through this service.
/// </summary>
public sealed class AppNavigationService
{
    /// <summary>Opens the developer console.</summary>
    public Task NavigateToDevConsoleAsync()
        => Shell.Current.GoToAsync(nameof(DevConsolePage));

    /// <summary>Opens the About &amp; Privacy page on its default Privacy tab.</summary>
    public Task NavigateToAboutAsync() => Shell.Current.GoToAsync(AppShell.AboutRoute);

    /// <summary>Opens the About &amp; Privacy page on its About tab, which lists the release notes of every version.</summary>
    public Task NavigateToReleaseHistoryAsync() =>
        Shell.Current.GoToAsync($"{AppShell.AboutRoute}?{AboutPrivacyViewModel.TabQueryKey}={AboutPrivacyViewModel.AboutTabQueryValue}");

    /// <summary>Opens the notification settings page.</summary>
    public Task NavigateToNotificationsAsync() => Shell.Current.GoToAsync(AppShell.NotificationsRoute);

    /// <summary>Opens the widgets page, where users pick, add and style the app's home-screen widgets.</summary>
    public Task NavigateToWidgetsAsync() => Shell.Current.GoToAsync(AppShell.WidgetsRoute);

    public Task NavigateToCustomizeAsync() => Shell.Current.GoToAsync(AppShell.CustomizeRoute);

    public Task NavigateToActiveWorkoutAsync() => Shell.Current.GoToAsync(AppShell.ActiveWorkoutRoute);

    /// <summary>Replaces the finished workout screen with the post-workout survey, so going back from the survey returns to where the workout was started; does nothing before the Shell exists.</summary>
    public Task NavigateToSurveyAsync() => Shell.Current is null ? Task.CompletedTask : Shell.Current.GoToAsync("../" + AppShell.SurveyRoute);

    /// <summary>Goes back one page; does nothing before the Shell exists.</summary>
    public Task NavigateBackAsync() => Shell.Current is null ? Task.CompletedTask : Shell.Current.GoToAsync("..");

    /// <summary>Shows a one-button message over the current page; does nothing before the Shell exists.</summary>
    public Task ShowMessageAsync(string title, string message, string dismiss) =>
        Shell.Current is null ? Task.CompletedTask : Shell.Current.DisplayAlertAsync(title, message, dismiss);

    /// <summary>Closes the navigation flyout drawer if open.</summary>
    public void CloseFlyout()
    {
        if (Shell.Current is not null)
        {
            Shell.Current.FlyoutIsPresented = false;
        }
    }
}
