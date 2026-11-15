using Ccw.Sports.BoxingTrainer.Maui.UiServices.About;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Navigation;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Privacy;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Privacy;
using Ccw.Foundation.Logging.Abstractions;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Ccw.Sports.BoxingTrainer.Maui.Features.About.ViewModels;

/// <summary>
/// View model of the About &amp; Privacy page, which has two tabs and opens on Privacy. About shows the publisher card, the app version and the
/// latest release notes; Privacy links the privacy policy and offers "Adapt privacy settings", which runs <see cref="PrivacySettingsService"/> and, when the
/// consent form cannot be shown, tells the user that no tracking is happening. The developer console button is hidden until
/// <see cref="PureSecretTapGate.RequiredTaps"/> taps on the page (<see cref="RegisterTapCommand"/>); the reveal is never stored,
/// so every new visit (<see cref="ResetCommand"/>) starts hidden again.
/// </summary>
public partial class AboutPrivacyViewModel(
    AboutService about,
    PrivacySettingsService privacySettings,
    PrivacyPolicyService privacyPolicy,
    AppNavigationService navigation,
    IAppLogger logger) : ObservableObject
{
    private const string LogCategory = "AboutPrivacy";

    private int _taps;

    /// <summary>True while the About tab is selected; the Privacy tab, which is the default, is shown otherwise.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsPrivacyTabSelected))]
    private bool isAboutTabSelected;

    /// <summary>True while the developer console button is revealed.</summary>
    [ObservableProperty]
    private bool isDevConsoleVisible;

    /// <summary>True after "Adapt privacy settings" found the consent form unavailable.</summary>
    [ObservableProperty]
    private bool isPrivacyUnavailableMessageVisible;

    /// <summary>The bullets of the latest release notes; empty when none are available.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNoChanges))]
    private IReadOnlyList<string> changes = [];

    /// <summary>True when no release notes are available for the installed version.</summary>
    public bool HasNoChanges => Changes.Count == 0;

    /// <summary>The publisher's web address as shown on the publisher card.</summary>
    public string PublisherHost => about.PublisherHost;

    /// <summary>True while the Privacy tab is selected.</summary>
    public bool IsPrivacyTabSelected => !IsAboutTabSelected;

    /// <summary>The installed app version.</summary>
    public string Version => about.Version;

    /// <summary>Reads the latest release notes shown under the version on the About tab.</summary>
    [RelayCommand]
    private async Task LoadAsync() => Changes = await about.GetLatestChangesAsync();

    /// <summary>Starts a fresh visit: Privacy tab, console hidden, tap count cleared, no stale message.</summary>
    [RelayCommand]
    private void Reset()
    {
        _taps = 0;
        IsDevConsoleVisible = false;
        IsPrivacyUnavailableMessageVisible = false;
        IsAboutTabSelected = false;
    }

    /// <summary>Counts a tap on the page and reveals the developer console once enough taps were made.</summary>
    [RelayCommand]
    private void RegisterTap()
    {
        _taps = PureSecretTapGate.Register(_taps, out var unlocked);
        if (unlocked && !IsDevConsoleVisible)
        {
            logger.Info(LogCategory, "DeveloperConsoleRevealed");
            IsDevConsoleVisible = true;
        }
    }

    /// <summary>Shows the About tab.</summary>
    [RelayCommand]
    private void ShowAbout() => IsAboutTabSelected = true;

    /// <summary>Shows the Privacy tab.</summary>
    [RelayCommand]
    private void ShowPrivacy() => IsAboutTabSelected = false;

    /// <summary>Opens the publisher's page.</summary>
    [RelayCommand]
    private Task OpenPublisherPageAsync()
    {
        logger.Info(LogCategory, "UserAction: OpenPublisherPage");
        return about.OpenPublisherPageAsync();
    }

    /// <summary>Opens the privacy policy in the language in effect.</summary>
    [RelayCommand]
    private Task OpenPrivacyPolicyAsync() => privacyPolicy.OpenPolicyAsync();

    /// <summary>Opens the privacy options flow, or shows the "no tracking" message when the consent form is unavailable.</summary>
    [RelayCommand]
    private async Task AdaptPrivacySettingsAsync()
    {
        logger.Info(LogCategory, "UserAction: AdaptPrivacySettings");
        var shown = await privacySettings.OpenAsync();
        IsPrivacyUnavailableMessageVisible = !shown;
        if (!shown)
        {
            logger.Info(LogCategory, "PrivacyOptionsUnavailable");
        }
    }

    /// <summary>Opens the developer console.</summary>
    [RelayCommand]
    private Task OpenDevConsoleAsync()
    {
        logger.Info(LogCategory, "UserAction: OpenDevConsole");
        return navigation.NavigateToDevConsoleAsync();
    }
}
