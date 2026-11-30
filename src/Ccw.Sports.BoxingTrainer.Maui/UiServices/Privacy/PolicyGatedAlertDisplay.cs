using Ccw.Foundation.UserPromptCoordination;

namespace Ccw.Sports.BoxingTrainer.Maui.UiServices.Privacy;

/// <summary>
/// Wraps Foundation's alert display so no alert (ads consent notice, review prompt, what's new) appears before the user
/// has answered the first-launch privacy notice (<see cref="PrivacyPolicyService.IsAccepted"/>) and finished or skipped the setup tour
/// (<c>OnboardingService.IsCompleted</c>), both passed in as one function. While either is pending it reports itself as unavailable, so callers that wait for availability (the Huawei consent notice) wait instead
/// of recording a decline, and confirm prompts return false like they do without a window. Once both are done, calls pass straight through. Registered after Foundation in <see cref="MauiProgram"/> so it replaces the default display.
/// </summary>
/// <param name="inner">Foundation's display that shows the alerts once the policy is accepted.</param>
/// <param name="canShowAlerts">True once the privacy policy is accepted (or not required) and the setup tour is done.</param>
public sealed class PolicyGatedAlertDisplay(IAlertDisplay inner, Func<bool> canShowAlerts) : IAlertDisplay, IAlertAvailability
{
    /// <inheritdoc />
    public bool IsAvailable => canShowAlerts() && (inner is not IAlertAvailability availability || availability.IsAvailable);

    /// <inheritdoc />
    public Task<bool> ConfirmAsync(string title, string message, string accept, string cancel) =>
        canShowAlerts() ? inner.ConfirmAsync(title, message, accept, cancel) : Task.FromResult(false);

    /// <inheritdoc />
    public Task InfoAsync(string title, string message, string ok) =>
        canShowAlerts() ? inner.InfoAsync(title, message, ok) : Task.CompletedTask;
}
