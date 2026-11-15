using Ccw.Foundation.UserPromptCoordination;

namespace Ccw.Sports.BoxingTrainer.Maui.UiServices.Privacy;

/// <summary>
/// Wraps Foundation's alert display so no alert (ads consent notice, review prompt, what's new) appears before the user
/// has answered the first-launch privacy notice (<see cref="PrivacyPolicyService.IsAccepted"/>, passed in as a function). While the notice
/// is pending it reports itself as unavailable, so callers that wait for availability (the Huawei consent notice) wait instead
/// of recording a decline, and confirm prompts return false like they do without a window. Builds that do not need the policy
/// prompt pass every call straight through. Registered after Foundation in <see cref="MauiProgram"/> so it replaces the default display.
/// </summary>
/// <param name="inner">Foundation's display that shows the alerts once the policy is accepted.</param>
/// <param name="isPolicyAccepted">True when the privacy policy is accepted or not required on this build.</param>
public sealed class PolicyGatedAlertDisplay(IAlertDisplay inner, Func<bool> isPolicyAccepted) : IAlertDisplay, IAlertAvailability
{
    /// <inheritdoc />
    public bool IsAvailable => isPolicyAccepted() && (inner is not IAlertAvailability availability || availability.IsAvailable);

    /// <inheritdoc />
    public Task<bool> ConfirmAsync(string title, string message, string accept, string cancel) =>
        isPolicyAccepted() ? inner.ConfirmAsync(title, message, accept, cancel) : Task.FromResult(false);

    /// <inheritdoc />
    public Task InfoAsync(string title, string message, string ok) =>
        isPolicyAccepted() ? inner.InfoAsync(title, message, ok) : Task.CompletedTask;
}
