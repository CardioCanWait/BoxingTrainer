using Microsoft.Maui.Controls;

namespace Ccw.Boxing.BoxingTrainer.Maui.Features.Privacy.Views;

/// <summary>
/// Single screen for both Huawei privacy answers (personalized ads and crash reports), shown modally from Privacy settings by
/// <see cref="UiServices.Privacy.PrivacyChoicesPromptService"/> in place of two separate dialogs. The switches start on the current
/// answers; <see cref="Result"/> completes with the new answers after Save, or with null after Cancel or the hardware back
/// button, in which case nothing changes.
/// </summary>
public partial class PrivacyChoicesPage : ContentPage
{
    private readonly Func<Task> _openPolicy;
    private readonly TaskCompletionSource<(bool AdsPersonalized, bool CrashReports)?> _result = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <param name="adsPersonalized">Current ad personalization answer.</param>
    /// <param name="crashReports">Current crash reports answer.</param>
    /// <param name="openPolicy">Opens the privacy policy page when the user taps the link; this screen is the only place the policy is linked after the first-launch notice.</param>
    public PrivacyChoicesPage(bool adsPersonalized, bool crashReports, Func<Task> openPolicy)
    {
        _openPolicy = openPolicy;
        InitializeComponent();
        AdsSwitch.IsToggled = adsPersonalized;
        CrashReportsSwitch.IsToggled = crashReports;
    }

    /// <summary>The new answers, or null when the user cancelled.</summary>
    public Task<(bool AdsPersonalized, bool CrashReports)?> Result => _result.Task;

    /// <inheritdoc />
    protected override bool OnBackButtonPressed()
    {
        _result.TrySetResult(null);
        return true;
    }

    private async void OnPolicyLinkTapped(object? sender, TappedEventArgs e) => await _openPolicy();

    private void OnSaveClicked(object? sender, EventArgs e) => _result.TrySetResult((AdsSwitch.IsToggled, CrashReportsSwitch.IsToggled));

    private void OnCancelClicked(object? sender, EventArgs e) => _result.TrySetResult(null);
}
