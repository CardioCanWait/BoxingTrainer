using System.Globalization;
using Ccw.Sports.BoxingTrainer.Maui;
using Ccw.Sports.BoxingTrainer.Maui.Features.Navigation.ViewModels;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Language;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Navigation;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Privacy;
using Ccw.Foundation.Abstractions;
using Ccw.Foundation.Consent;
using Ccw.Foundation.Language;
using Ccw.Foundation.Logging.Abstractions;
using NSubstitute;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Navigation;

/// <summary>
/// Verifies that <see cref="AppMenuViewModel"/> delegates privacy and language menu commands
/// to their respective underlying services, emits expected telemetry/logs, and reflects the
/// active language flag.
/// </summary>
[TestFixture]
public sealed class AppMenuViewModelTests
{
    private IConsentService _consentService = null!;
    private PrivacySettingsService _privacySettings = null!;
    private ILanguagePickerLauncher _languagePicker = null!;
    private ISettings _settings = null!;
    private AppLanguageService _appLanguage = null!;
    private SystemUiCulture _systemCulture = null!;
    private IAppLogger _logger = null!;
    private AppNavigationService _navigation = null!;
    private AppMenuViewModel _sut = null!;

    [SetUp]
    public void SetUp()
    {
        _consentService = Substitute.For<IConsentService>();
        _privacySettings = new PrivacySettingsService(_consentService);
        _languagePicker = Substitute.For<ILanguagePickerLauncher>();
        _settings = Substitute.For<ISettings>();
        _appLanguage = new AppLanguageService(
            _settings,
            new AppLanguageOptions(
                _ => { },
                [CultureInfo.GetCultureInfo("pl"), CultureInfo.GetCultureInfo("en")],
                () => LanguagePickerTexts.Default));
        _systemCulture = new SystemUiCulture("en-US");
        _logger = Substitute.For<IAppLogger>();
        _navigation = new AppNavigationService();

        _sut = new AppMenuViewModel(_navigation, _privacySettings, _languagePicker, _appLanguage, _systemCulture, _logger);
    }

    [Test]
    public async Task OpenPrivacySettingsCommand_InvokesPrivacyService_AndLogsUserAction()
    {
        _consentService.ShowPrivacyOptionsAsync().Returns(Task.CompletedTask);

        await _sut.OpenPrivacySettingsCommand.ExecuteAsync(null);

        await _consentService.Received(1).ShowPrivacyOptionsAsync();
        _logger.Received(1).Info("Menu", "UserAction: OpenPrivacySettings", Arg.Any<string>(), Arg.Any<string>());
    }

    [Test]
    public async Task OpenLanguagePickerCommand_InvokesLanguagePickerLauncher_AndLogsUserAction()
    {
        _languagePicker.ShowAsync().Returns(Task.CompletedTask);

        await _sut.OpenLanguagePickerCommand.ExecuteAsync(null);

        await _languagePicker.Received(1).ShowAsync();
        _logger.Received(1).Info("Menu", "UserAction: OpenLanguagePicker", Arg.Any<string>(), Arg.Any<string>());
    }

    [Test]
    public void InitialLanguageFlag_FollowsSystemCulture_WhenNoSavedChoice()
    {
        Assert.That(_sut.LanguageFlag, Is.EqualTo(LanguageFlags.For("en")));
    }

    [Test]
    public void RefreshLanguageFlag_UpdatesFlag_WhenLanguageChoiceChanges()
    {
        _settings.GetString(AppLanguageService.SettingsKey, string.Empty).Returns("pl");

        _sut.RefreshLanguageFlagCommand.Execute(null);

        Assert.That(_sut.LanguageFlag, Is.EqualTo(LanguageFlags.For("pl")));
    }

    [Test]
    public void AppResources_MenuStrings_AreConfigured()
    {
        Assert.Multiple(() =>
        {
            Assert.That(AppResources.PrivacySettingsLink, Is.Not.Null.And.Not.Empty);
            Assert.That(AppResources.LanguageSettingsLink, Is.Not.Null.And.Not.Empty);
            Assert.That(AppResources.PickLanguageLabel, Is.Not.Null.And.Not.Empty);
            Assert.That(AppResources.LanguagePickerSearchPlaceholder, Is.Not.Null.And.Not.Empty);
            Assert.That(AppResources.LanguagePickerSystemDefault, Is.Not.Null.And.Not.Empty);
            Assert.That(AppResources.CancelButton, Is.Not.Null.And.Not.Empty);
            Assert.That(AppResources.LanguageSavedTitle, Is.Not.Null.And.Not.Empty);
            Assert.That(AppResources.LanguageSavedMessage, Is.Not.Null.And.Not.Empty);
            Assert.That(AppResources.LanguageSavedOk, Is.Not.Null.And.Not.Empty);
        });
    }
}
