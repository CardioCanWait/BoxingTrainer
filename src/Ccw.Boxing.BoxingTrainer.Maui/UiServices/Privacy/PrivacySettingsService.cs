using Ccw.Foundation.Consent;

namespace Ccw.Boxing.BoxingTrainer.Maui.UiServices.Privacy;

/// <summary>
/// UI-facing entry to the privacy options: lets the main screen open Google's privacy form
/// (where consent is required) or the telemetry opt-out prompt, without the ViewModel depending
/// on Foundation consent internals. Delegates to <see cref="IConsentService"/>, whose
/// implementation is chosen per platform in the composition root.
/// </summary>
public sealed class PrivacySettingsService(IConsentService consent)
{
    /// <summary>Opens the privacy options flow appropriate for the current platform and consent state.</summary>
    public Task OpenAsync() => consent.ShowPrivacyOptionsAsync();
}
