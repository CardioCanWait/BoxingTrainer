using Microsoft.Maui.Controls;

namespace Ccw.Sports.BoxingTrainer.Maui.Features.Privacy.Views;

/// <summary>
/// Dialog-style page that <see cref="App"/> shows as the only page of the window on first launch of builds whose store requires an
/// explicit privacy policy prompt (created by <see cref="UiServices.Privacy.PrivacyPolicyService"/>). It shows the short message, a tappable link that opens the policy (opened through the
/// callback so the page needs no knowledge of the address) and two buttons (personalized ads, or ads without
/// personalization; both open the app), plus an opt-in switch for crash reports and anonymous usage counts. It is the one and only privacy notice of the Huawei build, so it covers the policy, the ad
/// choice and the crash data choice together. <see cref="Result"/> completes with the chosen <see cref="PrivacyPolicyChoice"/>; the hardware back button is swallowed so the choice cannot be skipped.
/// </summary>
public partial class PrivacyPolicyPromptPage : ContentPage
{
    private readonly Func<Task> _openPolicy;
    private readonly TaskCompletionSource<PrivacyPolicyChoice> _result = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <param name="openPolicy">Opens the privacy policy page when the user taps the link.</param>
    public PrivacyPolicyPromptPage(Func<Task> openPolicy)
    {
        _openPolicy = openPolicy;
        InitializeComponent();
    }

    /// <summary>Completes with the user's answer to the notice.</summary>
    public Task<PrivacyPolicyChoice> Result => _result.Task;

    /// <summary>Whether the user switched on crash reports and anonymous usage counts (opt-in, off by default); read after <see cref="Result"/> completes.</summary>
    public bool CrashReportsAllowed { get; private set; }

    /// <inheritdoc />
    protected override bool OnBackButtonPressed() => true;

    private async void OnPolicyLinkTapped(object? sender, TappedEventArgs e) => await _openPolicy();

    // The switch is captured on the UI thread at the moment of the answer, before the awaiting code resumes elsewhere.
    private void OnAgreePersonalizedClicked(object? sender, EventArgs e)
    {
        CrashReportsAllowed = CrashReportsSwitch.IsToggled;
        _result.TrySetResult(PrivacyPolicyChoice.AgreedPersonalizedAds);
    }

    private void OnAgreeBasicClicked(object? sender, EventArgs e)
    {
        CrashReportsAllowed = CrashReportsSwitch.IsToggled;
        _result.TrySetResult(PrivacyPolicyChoice.AgreedWithoutPersonalization);
    }
}
