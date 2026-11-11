namespace Ccw.Boxing.BoxingTrainer.CompositionRoot;

/// <summary>
/// Service keys that connect the shared MAUI head to the native composition roots for consent notices.
/// The head registers localized notice texts (it owns AppResources) under a key, and the Android composition root
/// reads them when it builds a store-specific consent provider, so the head never references store-specific packages.
/// </summary>
public static class ConsentNoticeKeys
{
    /// <summary>Key of the <c>Func&lt;ConsentPromptTexts&gt;</c> holding the Huawei Ads consent notice texts (resolved when the notice is shown).</summary>
    public const string HuaweiAds = "huawei-ads-consent-notice";

    /// <summary>
    /// Key of the <c>Action&lt;bool, bool&gt;</c> (personalized ads allowed, crash reports allowed) that stores the Huawei answers. The shared head calls it when its
    /// single first-launch privacy notice has collected both choices, so the Huawei consent provider finds the answers and does not ask again.
    /// Registered only by the Huawei composition root.
    /// </summary>
    public const string HuaweiConsentChoicesWriter = "huawei-consent-choices-writer";

    /// <summary>
    /// Key of the <c>Func&lt;(bool AdsPersonalized, bool CrashReports), Task&lt;(bool AdsPersonalized, bool CrashReports)?&gt;&gt;</c> that shows the one combined Huawei
    /// privacy screen (given the current answers, returning the new ones or null when cancelled). The head registers it; the Huawei composition root hands it to the
    /// Huawei consent provider so Privacy settings asks one question instead of two.
    /// </summary>
    public const string HuaweiPrivacyChoicesPrompt = "huawei-privacy-choices-prompt";

    /// <summary>Key of the <c>Func&lt;ConsentPromptTexts&gt;</c> holding the Huawei crash report (Sentry) consent notice texts (resolved when the notice is shown).</summary>
    public const string HuaweiTelemetry = "huawei-telemetry-consent-notice";
}
