using Ccw.Foundation.Consent;

namespace Ccw.Sports.BoxingTrainer.Maui.UiServices.Privacy;

/// <summary>
/// UI-facing entry to the privacy options: lets the About &amp; Privacy page open Google's privacy form
/// (where consent is required) or the telemetry opt-out prompt, without the ViewModel depending
/// on Foundation consent internals. Delegates to <see cref="IConsentService"/>, whose
/// implementation is chosen per platform in the composition root. The consent state can stay unresolved when the ad
/// provider's consent form cannot be loaded (for example when the ad account is suspended); <see cref="OpenAsync"/> then
/// reports that nothing could be shown so the page can tell the user instead of doing nothing.
/// </summary>
public sealed class PrivacySettingsService(IConsentService consent, TimeSpan? resolveTimeout = null)
{
    private static readonly TimeSpan DefaultResolveTimeout = TimeSpan.FromSeconds(5);

    /// <summary>
    /// Opens the privacy options flow appropriate for the current platform and consent state. Returns false when nothing could
    /// be shown (the consent state could not be resolved in time, the SDK form failed to load, no window for the telemetry prompt),
    /// true when the flow was shown and completed or dismissed.
    /// </summary>
    public async Task<bool> OpenAsync()
    {
        if (!await EnsureResolvedAsync().ConfigureAwait(false))
        {
            return false;
        }

        return await consent.ShowPrivacyOptionsAsync().ConfigureAwait(false);
    }

    private async Task<bool> EnsureResolvedAsync()
    {
        if (consent.Current.IsResolved)
        {
            return true;
        }

        using var timeout = new CancellationTokenSource(resolveTimeout ?? DefaultResolveTimeout);
        try
        {
            await consent.GatherAsync(timeout.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            // Timed out: the consent provider never answered, so the state below stays unresolved.
        }

        return consent.Current.IsResolved;
    }
}
