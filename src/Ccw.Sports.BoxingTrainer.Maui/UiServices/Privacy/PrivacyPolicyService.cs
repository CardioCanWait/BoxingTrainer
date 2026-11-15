using Ccw.Sports.BoxingTrainer.Maui.Composition;
using Ccw.Sports.BoxingTrainer.Maui.Features.Privacy.Views;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Language;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Privacy;
using Ccw.Foundation.Abstractions;
using Ccw.Foundation.Language;
using Ccw.Foundation.Maui.Logging;
using Microsoft.Maui.ApplicationModel;

namespace Ccw.Sports.BoxingTrainer.Maui.UiServices.Privacy;

/// <summary>
/// Owns the privacy policy of the app on the UI side: it opens the policy page in the language in effect (see
/// <see cref="PurePrivacyPolicyUrl"/>) and, on builds whose store requires it (Huawei AppGallery, rule 7.5), supplies the
/// first-launch prompt that asks the user to read the policy and choose how ads are handled. <see cref="App"/> shows that prompt as the only page of
/// the window and builds the shell only after <see cref="AskAsync"/> has stored the answer, so nothing of the app runs before the answer.
/// The notice is the only privacy notice of that build: it also carries the ad personalization choice, which is handed to the
/// store's consent provider through <c>recordPrivacyChoices</c> (personalized ads, crash reports; null where the store has no such step).
/// The crash reports choice is an opt-in switch on the same notice, off unless the user turns it on.
/// The answer is stored in <see cref="ISettings"/>, so the prompt appears once. Either answer opens the app: no choice stops it. Until the
/// notice has been answered <see cref="PolicyGatedAlertDisplay"/> keeps every other alert (such as the Huawei Ads notice) back, so the
/// notice is always the first thing the user answers.
/// </summary>
public sealed class PrivacyPolicyService(
    ISettings settings,
    AppLanguageService appLanguage,
    SystemUiCulture systemCulture,
    AppLoggerService logger,
    Action<bool, bool>? recordPrivacyChoices = null)
{
    private const string LogCategory = "PrivacyPolicy";
    private const string AcceptedKey = "PrivacyPolicyAccepted";

    /// <summary>True when no prompt is needed: this build does not require it, or the user already agreed.</summary>
    public bool IsAccepted => !BuildFlavor.PrivacyPolicyPromptRequired || settings.GetBool(AcceptedKey, false);

    /// <summary>The privacy policy address for the language in effect.</summary>
    public Uri PolicyUrl => new(PurePrivacyPolicyUrl.For(EffectiveCultureName()));

    /// <summary>Opens the privacy policy page in the system browser.</summary>
    public Task OpenPolicyAsync()
    {
        logger.Info(LogCategory, "UserAction: OpenPrivacyPolicy");
        return Launcher.OpenAsync(PolicyUrl);
    }

    /// <summary>Creates the first-launch prompt page, whose link opens the policy.</summary>
    public PrivacyPolicyPromptPage CreatePromptPage() => new(OpenPolicyAsync);

    /// <summary>
    /// Waits for the user's answer on <paramref name="promptPage"/> and stores it: the ad personalization choice and the crash reports
    /// choice (so the store's own notices never ask again), then the acknowledgement of the notice. No answer stops the app: declining
    /// personalization or crash reports only means no personal data is used; ads are still shown, not personalized.
    /// </summary>
    public async Task AskAsync(PrivacyPolicyPromptPage promptPage)
    {
        var choice = await promptPage.Result.ConfigureAwait(false);
        var personalized = choice == PrivacyPolicyChoice.AgreedPersonalizedAds;
        var crashReports = promptPage.CrashReportsAllowed;
        // The choices are stored before the acknowledgement so no reader can see the acknowledgement without them.
        recordPrivacyChoices?.Invoke(personalized, crashReports);
        settings.SetBool(AcceptedKey, true);
        logger.Info(LogCategory, $"UserAction: PrivacyNoticeAnswered, personalizedAds={personalized}, crashReports={crashReports}");
    }

    private string EffectiveCultureName()
    {
        var selected = appLanguage.Current.CultureCode;
        return string.IsNullOrWhiteSpace(selected) ? systemCulture.Name : selected;
    }
}
