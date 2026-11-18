using System.Globalization;
using Ccw.Foundation.WhatsNew;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.About;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Navigation;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Privacy;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Privacy;
using Ccw.Foundation.Logging.Abstractions;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Ccw.Sports.BoxingTrainer.Maui.Features.About.ViewModels;

/// <summary>
/// View model of the About &amp; Privacy page, which has two tabs and opens on Privacy unless the navigation query asks for About
/// (<see cref="TabQueryKey"/>=<see cref="AboutTabQueryValue"/>, sent by the What's new popup's "Show previous changes"; Shell passes the
/// query to the page's binding context through <see cref="IQueryAttributable"/>). About shows the publisher card, the app
/// version and the release notes of every bundled version, newest first, each under its version and date; Privacy links the privacy policy and offers "Adapt privacy settings", which runs <see cref="PrivacySettingsService"/> and, when the
/// consent form cannot be shown, tells the user that no tracking is happening. The developer console button is hidden until
/// <see cref="PureSecretTapGate.RequiredTaps"/> taps on the page (<see cref="RegisterTapCommand"/>); the reveal is never stored,
/// so every new visit (<see cref="ResetCommand"/>) starts hidden again.
/// </summary>
public partial class AboutPrivacyViewModel(
    AboutService about,
    PrivacySettingsService privacySettings,
    PrivacyPolicyService privacyPolicy,
    IAppNavigationService navigation,
    IAppLogger logger) : ObservableObject, IQueryAttributable
{
    /// <summary>Navigation query key that selects the tab the visit opens on.</summary>
    public const string TabQueryKey = "tab";

    /// <summary>Value of <see cref="TabQueryKey"/> that opens the About tab.</summary>
    public const string AboutTabQueryValue = "about";

    private const string LogCategory = "AboutPrivacy";

    private int _taps;
    private bool _openOnAboutTab;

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

    /// <summary>The release notes of every bundled version, newest first; empty when none are available.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNoChanges))]
    private IReadOnlyList<ReleaseNotesItem> releases = [];

    /// <summary>True when no release notes are available.</summary>
    public bool HasNoChanges => Releases.Count == 0;

    /// <summary>The publisher's web address as shown on the publisher card.</summary>
    public string PublisherHost => about.PublisherHost;

    /// <summary>True while the Privacy tab is selected.</summary>
    public bool IsPrivacyTabSelected => !IsAboutTabSelected;

    /// <summary>The installed app version.</summary>
    public string Version => about.Version;

    /// <summary>Remembers a request to open the next visit (<see cref="ResetCommand"/>) on the About tab instead of Privacy.</summary>
    void IQueryAttributable.ApplyQueryAttributes(IDictionary<string, object> query) =>
        _openOnAboutTab = query.TryGetValue(TabQueryKey, out var tab) && AboutTabQueryValue.Equals(tab as string, StringComparison.Ordinal);

    /// <summary>Reads the release notes of every bundled version shown under the version on the About tab.</summary>
    [RelayCommand]
    private async Task LoadAsync()
    {
        var culture = CultureInfo.CurrentCulture;
        Releases = (await about.GetReleaseHistoryAsync())
            .Select(entry => new ReleaseNotesItem(ReleaseNotesFormatting.FormatReleaseLine(entry, culture), entry.Bullets))
            .ToList();
    }

    /// <summary>
    /// Starts a fresh visit: Privacy tab (or About when the navigation query asked for it, once), console hidden,
    /// tap count cleared, no stale message.
    /// </summary>
    [RelayCommand]
    private void Reset()
    {
        _taps = 0;
        IsDevConsoleVisible = false;
        IsPrivacyUnavailableMessageVisible = false;
        IsAboutTabSelected = _openOnAboutTab;
        _openOnAboutTab = false;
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
