using System.Globalization;
using Ccw.Sports.BoxingTrainer.Maui;
using Ccw.Sports.BoxingTrainer.Maui.Features.Navigation.ViewModels;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Language;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Navigation;
using Ccw.Foundation.Abstractions;
using Ccw.Foundation.Language;
using Ccw.Foundation.Logging.Abstractions;
using NSubstitute;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Navigation;

/// <summary>
/// Verifies that <see cref="AppMenuViewModel"/> delegates language menu commands
/// to their respective underlying services, emits expected telemetry/logs, and reflects the
/// active language flag.
/// </summary>
[TestFixture]
public sealed class AppMenuViewModelTests
{
    private ILanguagePickerLauncher _languagePicker = null!;
    private ISettings _settings = null!;
    private AppLanguageService _appLanguage = null!;
    private SystemUiCulture _systemCulture = null!;
    private IAppLogger _logger = null!;
    private IAppNavigationService _navigation = null!;
    private AppMenuViewModel _sut = null!;

    [SetUp]
    public void SetUp()
    {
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
        _navigation = Substitute.For<IAppNavigationService>();

        _sut = new AppMenuViewModel(_navigation, _languagePicker, _appLanguage, _systemCulture, _logger);
    }

    [Test]
    public void OpenAboutAndPrivacyCommand_IsAlwaysAvailable()
    {
        Assert.That(_sut.OpenAboutAndPrivacyCommand.CanExecute(null), Is.True);
    }

    [Test]
    public void OpenWhatsNewCommand_IsAlwaysAvailable()
    {
        Assert.That(_sut.OpenWhatsNewCommand.CanExecute(null), Is.True);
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
            Assert.That(AppResources.AboutAndPrivacyLink, Is.Not.Null.And.Not.Empty);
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
