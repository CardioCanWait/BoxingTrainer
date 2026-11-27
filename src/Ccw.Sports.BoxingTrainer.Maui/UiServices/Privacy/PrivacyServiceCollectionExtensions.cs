using Ccw.Sports.BoxingTrainer.CompositionRoot;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Language;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Onboarding;
using Ccw.Foundation.Abstractions;
using Ccw.Foundation.Language;
using Ccw.Foundation.Maui.Logging;
using Ccw.Foundation.UserPromptCoordination;
using Microsoft.Extensions.DependencyInjection;

namespace Ccw.Sports.BoxingTrainer.Maui.UiServices.Privacy;

/// <summary>
/// Registers the app's privacy services in one place so <see cref="MauiProgram"/> stays small: the privacy options entry
/// (<see cref="PrivacySettingsService"/>), the privacy policy prompt and link (<see cref="PrivacyPolicyService"/>) and the
/// alert display that holds back other alerts until the policy is accepted and the setup tour is done (<see cref="PolicyGatedAlertDisplay"/>).
/// </summary>
public static class PrivacyServiceCollectionExtensions
{
    /// <summary>
    /// Adds the privacy services. Call it after Foundation is registered: the gated alert display replaces Foundation's default
    /// <see cref="IAlertDisplay"/> because the last registration wins.
    /// </summary>
    public static IServiceCollection AddPrivacy(this IServiceCollection services)
    {
        services.AddSingleton<PrivacySettingsService>();
        services.AddSingleton(sp => new PrivacyPolicyService(
            sp.GetRequiredService<ISettings>(),
            sp.GetRequiredService<AppLanguageService>(),
            sp.GetRequiredService<SystemUiCulture>(),
            sp.GetRequiredService<AppLoggerService>(),
            // Only the Huawei composition root registers this writer; elsewhere the policy prompt carries no ad or crash data choice.
            sp.GetKeyedService<Action<bool, bool>>(ConsentNoticeKeys.HuaweiConsentChoicesWriter)));
        services.AddSingleton<PrivacyChoicesPromptService>();
        // The Huawei composition root passes this to its consent provider so Privacy settings shows one screen for both questions.
        services.AddKeyedSingleton<Func<(bool AdsPersonalized, bool CrashReports), Task<(bool AdsPersonalized, bool CrashReports)?>>>(
            ConsentNoticeKeys.HuaweiPrivacyChoicesPrompt,
            (sp, _) => sp.GetRequiredService<PrivacyChoicesPromptService>().ShowAsync);
        services.AddSingleton<IAlertDisplay>(sp => new PolicyGatedAlertDisplay(
            new MauiAlertDisplay(),
            () => sp.GetRequiredService<PrivacyPolicyService>().IsAccepted && sp.GetRequiredService<OnboardingService>().IsCompleted));
        return services;
    }
}
