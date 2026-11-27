using Ccw.Sports.BoxingTrainer.Maui.Features.Privacy.Views;
using Ccw.Sports.BoxingTrainer.Maui.Features.TrainingSetup.Views;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.CuratedCatalog;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Notifications;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Onboarding;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Privacy;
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
            ShowTourOrShell(window);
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
            await MainThread.InvokeOnMainThreadAsync(() => ShowTourOrShell(window));
        }
        catch (Exception exception)
        {
            _services.GetRequiredService<AppLoggerService>().Error("PrivacyPolicy", $"Starting the app after the privacy policy prompt failed: {exception.Message}");
        }
    }

    /// <summary>Puts the setup tour on the window while it is not done, and the shell otherwise.</summary>
    private void ShowTourOrShell(Window window)
    {
        var onboarding = _services.GetRequiredService<OnboardingService>();
        if (onboarding.IsCompleted)
        {
            ShowShell(window);
            return;
        }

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
            ShowShell(window);
        }
        catch (Exception exception)
        {
            _services.GetRequiredService<AppLoggerService>().Error("Onboarding", $"Starting the app after the setup tour failed: {exception.Message}");
        }
    }

    private void ShowShell(Window window)
    {
        window.Page = _services.GetRequiredService<AppShell>();
        StartApp(window);
    }

    /// <summary>Starts the app's background work and hooks for a window whose page is the shell.</summary>
    private void StartApp(Window window)
    {
        if (Interlocked.Exchange(ref _appStarted, 1) != 0)
        {
            return;
        }

        _services.GetRequiredService<CuratedCatalogLaunchSync>().Start();
        _services.GetRequiredService<NotificationRouteNavigator>().Attach();
        _services.GetRequiredService<NotificationAppLifecycle>().Attach(window);
    }
}
