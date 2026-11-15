namespace Ccw.Sports.BoxingTrainer.Maui.Features.Privacy.Views;

/// <summary>
/// The answer to the single first-launch privacy notice: personalized ads, or ads that use no personal data. Either answer opens
/// the app. Returned by <see cref="PrivacyPolicyPromptPage"/> and stored by <c>PrivacyPolicyService</c>.
/// </summary>
public enum PrivacyPolicyChoice
{
    /// <summary>The user agreed to the policy and allows personalized ads.</summary>
    AgreedPersonalizedAds,

    /// <summary>The user agreed to the policy but does not allow personalization; ads are still shown, not personalized.</summary>
    AgreedWithoutPersonalization,
}
