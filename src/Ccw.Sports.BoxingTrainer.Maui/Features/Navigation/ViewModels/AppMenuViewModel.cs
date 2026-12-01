using Ccw.Sports.BoxingTrainer.Maui.UiServices.Language;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Navigation;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Language;
using Ccw.Foundation.Language;
using Ccw.Foundation.Logging.Abstractions;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Ccw.Sports.BoxingTrainer.Maui.Features.Navigation.ViewModels;

/// <summary>
/// View-model of the app's drawer menu (the hamburger menu of the Shell). It manages app-wide destinations
/// such as About &amp; Privacy, Training settings, Notifications, Widgets and the in-app Language picker, delegating to <see cref="ILanguagePickerLauncher"/>, and <see cref="IAppNavigationService"/>. It also exposes the
/// flag of the language in effect for the language row; <see cref="RefreshLanguageFlagCommand"/> re-reads it whenever the
/// drawer opens, because the picker (Foundation) offers no change notification.
/// </summary>
public partial class AppMenuViewModel(
    IAppNavigationService navigation,
    ILanguagePickerLauncher languagePicker,
    AppLanguageService appLanguage,
    SystemUiCulture systemCulture,
    IAppLogger logger) : ObservableObject
{
    private const string LogCategory = "Menu";

    /// <summary>Flag of the language in effect (the explicit choice, or the device language for system default).</summary>
    [ObservableProperty]
    private string languageFlag = PureLanguageFlag.Resolve(
        appLanguage.Current.CultureCode, systemCulture.Name, LanguageFlags.For, LanguageFlags.Globe);

    /// <summary>Re-reads the saved language so the drawer row shows the current flag.</summary>
    [RelayCommand]
    private void RefreshLanguageFlag() => LanguageFlag = PureLanguageFlag.Resolve(
        appLanguage.Current.CultureCode, systemCulture.Name, LanguageFlags.For, LanguageFlags.Globe);

    /// <summary>Closes the drawer and opens the About tab, which lists what is new in each version: a shortcut past the Privacy tab.</summary>
    [RelayCommand]
    private Task OpenWhatsNewAsync()
    {
        logger.Info(LogCategory, "UserAction: OpenWhatsNew");
        navigation.CloseFlyout();
        return navigation.NavigateToReleaseHistoryAsync();
    }

    /// <summary>Closes the drawer and opens the About &amp; Privacy page.</summary>
    [RelayCommand]
    private Task OpenAboutAndPrivacyAsync()
    {
        logger.Info(LogCategory, "UserAction: OpenAboutAndPrivacy");
        navigation.CloseFlyout();
        return navigation.NavigateToAboutAsync();
    }

    [RelayCommand]
    private Task OpenLanguagePickerAsync()
    {
        logger.Info(LogCategory, "UserAction: OpenLanguagePicker");
        navigation.CloseFlyout();
        return languagePicker.ShowAsync();
    }

    /// <summary>Closes the drawer and opens the widgets page.</summary>
    [RelayCommand]
    private Task OpenWidgetsAsync()
    {
        logger.Info(LogCategory, "UserAction: OpenWidgets");
        navigation.CloseFlyout();
        return navigation.NavigateToWidgetsAsync();
    }

    /// <summary>Closes the drawer and opens the training settings page.</summary>
    [RelayCommand]
    private Task OpenTrainingSettingsAsync()
    {
        logger.Info(LogCategory, "UserAction: OpenTrainingSettings");
        navigation.CloseFlyout();
        return navigation.NavigateToTrainingSettingsAsync();
    }

    /// <summary>Closes the drawer and opens the app's notification settings.</summary>
    [RelayCommand]
    private Task OpenNotificationsAsync()
    {
        logger.Info(LogCategory, "UserAction: OpenNotifications");
        navigation.CloseFlyout();
        return navigation.NavigateToNotificationsAsync();
    }
}
