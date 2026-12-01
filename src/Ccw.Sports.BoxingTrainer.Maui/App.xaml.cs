using Ccw.Sports.BoxingTrainer.Maui.Features.Privacy.Views;
using Ccw.Sports.BoxingTrainer.Maui.Features.TrainingSetup.Views;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.AppUpdate;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.CuratedCatalog;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Notifications;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Onboarding;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Privacy;
using Ccw.Foundation;
using Ccw.Foundation.Abstractions;
using Ccw.Foundation.Language;
using Ccw.Foundation.Maui.Logging;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Maui.ApplicationModel;

namespace Ccw.Sports.BoxingTrainer.Maui;

/// <summary>
/// Hosts the MAUI application root and prepares app-wide state before the first window is created:
/// on builds whose store requires it, it shows the privacy policy prompt as the first and only page until the user agrees (see <see cref="PrivacyPolicyService"/>),
/// then, until it was finished or skipped once, the setup tour (see <see cref="OnboardingService"/>), also as the only page.
/// It clears the obsolete debug language override and applies the saved app language choice. The shell is resolved from
/// the container, and the app's background work starts, only once neither page is in the way.
/// </summary>
public partial class App : Microsoft.Maui.Controls.Application
{
    private readonly IServiceProvider _services;
    private int _appStarted;
    private Window? _tourWindow;

    public App(IServiceProvider services, ISettings settings, AppLanguageService languageService)
    {
        _services = services;
        LegacyLanguageOverride.Clear(settings);
        languageService.ApplySaved();
        // The design system is dark-only (see Resources/Styles/Semantic.xaml); native chrome such as dialogs and pickers must follow it whatever the system theme is.
        UserAppTheme = AppTheme.Dark;
        InitializeComponent();
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        var policy = _services.GetRequiredService<PrivacyPolicyService>();
        if (policy.IsAccepted)
        {
            var window = new Window();
            ShowTourOrShell(window, isOnScreen: false);
            return window;
        }

        // A store that requires the first-launch privacy policy prompt (Huawei) gets the prompt as the only page: the shell, its data loading
        // and the notification hooks are not created until the user agrees, so nothing of the app runs before that answer.
        var promptPage = policy.CreatePromptPage();
        var promptWindow = new Window(promptPage);
        _ = ContinueAfterPolicyAsync(policy, promptPage, promptWindow);
        return promptWindow;
    }

    /// <summary>Waits for the answer to the policy prompt: once the user has chosen an ad option the app goes on. Every answer opens the app.</summary>
    private async Task ContinueAfterPolicyAsync(PrivacyPolicyService policy, PrivacyPolicyPromptPage promptPage, Window window)
    {
        try
        {
            await policy.AskAsync(promptPage);
            await MainThread.InvokeOnMainThreadAsync(() => ShowTourOrShell(window, isOnScreen: true));
        }
        catch (Exception exception)
        {
            _services.GetRequiredService<AppLoggerService>().Error("PrivacyPolicy", $"Starting the app after the privacy policy prompt failed: {exception.Message}");
        }
    }

    /// <summary>Puts the setup tour on the window while it is not done, and the shell otherwise. <paramref name="isOnScreen"/> says the window is already showing a page.</summary>
    private void ShowTourOrShell(Window window, bool isOnScreen)
    {
        var onboarding = _services.GetRequiredService<OnboardingService>();
        if (onboarding.IsCompleted)
        {
            ShowShell(window, isOnScreen);
            return;
        }

        _tourWindow = window;
        window.Page = _services.GetRequiredService<OnboardingPage>();
        _ = ContinueAfterTourAsync(onboarding, window);
    }

    /// <summary>Waits until the tour is finished or skipped, then opens the app.</summary>
    private async Task ContinueAfterTourAsync(OnboardingService onboarding, Window window)
    {
        try
        {
            // Resumes on the UI thread, where the window was shown.
            await onboarding.Completion;
            // A recreated window replaces the one before it: only the latest one gets the shell.
            if (ReferenceEquals(window, _tourWindow))
            {
                ShowShell(window, isOnScreen: true);
            }
        }
        catch (Exception exception)
        {
            _services.GetRequiredService<AppLoggerService>().Error("Onboarding", $"Starting the app after the setup tour failed: {exception.Message}");
        }
    }

    private void ShowShell(Window window, bool isOnScreen)
    {
        window.Page = _services.GetRequiredService<AppShell>();
        StartApp(window, isOnScreen);
    }

    /// <summary>Starts the app's background work and hooks for a window whose page is the shell.</summary>
    private void StartApp(Window window, bool isOnScreen)
    {
        if (Interlocked.Exchange(ref _appStarted, 1) != 0)
        {
            return;
        }

        _services.GetRequiredService<CuratedCatalogLaunchSync>().Start();
        _services.GetRequiredService<NotificationRouteNavigator>().Attach();
        var notifications = _services.GetRequiredService<NotificationAppLifecycle>();
        notifications.Attach(window);
        // Checks for a newer version of the app and, when the user has not dismissed it, shows the "new version" pop-up; the top-bar Update badge follows the same check.
        _services.GetRequiredService<UpdatePopupCoordinator>().Attach(window);
        if (isOnScreen)
        {
            // The window was activated before the shell and its hooks existed, so this start's foreground check, and Foundation's Shell screen tracking
            // (attached by a startup call once a Shell exists), would otherwise wait for the next return to the app.
            _ = notifications.HandleForegroundAsync();
            _ = _services.GetService<IAppStartupSequence>()?.StartAsync();
        }
    }
}
