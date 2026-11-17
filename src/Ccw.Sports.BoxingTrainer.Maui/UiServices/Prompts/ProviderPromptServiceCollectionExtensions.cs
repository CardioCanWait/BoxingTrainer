using Ccw.Foundation.Consent;
using Ccw.Foundation.Review;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.About;
using Ccw.Foundation.WhatsNew;
using Microsoft.Extensions.DependencyInjection;

namespace Ccw.Sports.BoxingTrainer.Maui.UiServices.Prompts;

/// <summary>
/// Registers the localized texts and colors of the Foundation prompts the app shows (review request, Huawei Ads consent
/// notice and what's new popup). Ads show no prompt of their own: placements are registered in the ad registry and shown
/// directly at natural transition points. Every text is read when its prompt opens, so
/// it follows the language in effect then. Called by <see cref="MauiProgram"/> after Foundation, and kept in its own
/// class so the bootstrap class stays within the class coupling limit.
/// </summary>
public static class ProviderPromptServiceCollectionExtensions
{
    public static IServiceCollection AddProviderPromptOptions(this IServiceCollection services)
    {
        services.AddReview(new ReviewPromptOptions(() => new ReviewPromptTexts(
            AppResources.ReviewPromptTitle, AppResources.ReviewPromptMessage,
            AppResources.ReviewPromptRateButton, AppResources.ReviewPromptLaterButton)));
        // Huawei Ads consent notice texts (used only by the Huawei flavor); read when the notice is shown so they follow the app language.
        services.AddKeyedSingleton<Func<ConsentPromptTexts>>(CompositionRoot.ConsentNoticeKeys.HuaweiAds, (_, _) => () => new ConsentPromptTexts(
            AppResources.HuaweiConsentTitle, AppResources.HuaweiConsentMessage,
            AppResources.HuaweiConsentAllow, AppResources.HuaweiConsentDeny));
        // Huawei crash report (Sentry) consent notice texts, used only to change the choice later from Privacy settings.
        services.AddKeyedSingleton<Func<ConsentPromptTexts>>(CompositionRoot.ConsentNoticeKeys.HuaweiTelemetry, (_, _) => () => new ConsentPromptTexts(
            AppResources.HuaweiTelemetryConsentTitle, AppResources.HuaweiTelemetryConsentMessage,
            AppResources.HuaweiConsentAllow, AppResources.HuaweiConsentDeny));
        // Shows the newest entry of the bundled release-notes history once after an update; the texts are read when the
        // popup opens. Its "Show previous changes" button opens the About tab through WhatsNewHistoryNavigator.
        services.AddWhatsNew(new WhatsNewOptions(
            () => new WhatsNewTexts(
                AppResources.WhatsNewTitle, AppResources.WhatsNewDismissButton, AppResources.WhatsNewShowPreviousChanges),
            colorsProvider: () => new WhatsNewColors(
                ThemeColor("BackgroundColor"), ThemeColor("PrimaryTextColor"), ThemeColor("AccentColor"), ThemeColor("OnAccentColor"))));
        services.AddSingleton<IWhatsNewHistoryNavigator, WhatsNewHistoryNavigator>();
        return services;
    }

    /// <summary>Reads a color of the app theme (Colors.xaml), so the What's new popup matches the rest of the app.</summary>
    private static Color ThemeColor(string key) =>
        Microsoft.Maui.Controls.Application.Current?.Resources.TryGetValue(key, out var value) == true && value is Color color
            ? color
            : throw new InvalidOperationException($"Theme color '{key}' is not defined.");
}
