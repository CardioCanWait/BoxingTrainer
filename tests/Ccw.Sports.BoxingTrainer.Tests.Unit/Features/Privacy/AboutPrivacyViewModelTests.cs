using Ccw.Sports.BoxingTrainer.Maui.Features.About.ViewModels;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.About;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Navigation;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Privacy;
using Ccw.Foundation.Consent;
using Ccw.Foundation.Logging.Abstractions;
using Ccw.Foundation.WhatsNew;
using NSubstitute;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Privacy;

/// <summary>
/// Verifies <see cref="AboutPrivacyViewModel"/>: the developer console is hidden until eight taps and hidden again on every new visit,
/// the tabs switch, and "Adapt privacy settings" shows the "no tracking" message exactly when the consent form cannot be shown.
/// </summary>
[TestFixture]
public sealed class AboutPrivacyViewModelTests
{
    private IConsentService _consent = null!;
    private IWhatsNewSource _notes = null!;

    private AboutPrivacyViewModel CreateSut()
    {
        _consent = Substitute.For<IConsentService>();
        var privacy = new PrivacySettingsService(_consent, TimeSpan.FromMilliseconds(20));
        _notes = Substitute.For<IWhatsNewSource>();
        var installed = Substitute.For<IInstalledVersionSource>();
        installed.GetInstalledVersion().Returns("2.3.4");
        var logger = Substitute.For<IAppLogger>();
        return new AboutPrivacyViewModel(new AboutService(installed, _notes, logger), privacy, null!, new AppNavigationService(), logger);
    }

    [Test]
    public void DevConsole_IsHiddenInitially_AndRevealedOnlyAfterEightTaps()
    {
        var sut = CreateSut();

        for (var i = 0; i < 7; i++)
        {
            sut.RegisterTapCommand.Execute(null);
        }

        Assert.That(sut.IsDevConsoleVisible, Is.False);
        sut.RegisterTapCommand.Execute(null);
        Assert.That(sut.IsDevConsoleVisible, Is.True);
    }

    [Test]
    public void Reset_HidesTheConsoleAgain_AndRequiresAFullNewRunOfTaps()
    {
        var sut = CreateSut();
        for (var i = 0; i < 8; i++)
        {
            sut.RegisterTapCommand.Execute(null);
        }

        sut.ResetCommand.Execute(null);

        Assert.That(sut.IsDevConsoleVisible, Is.False);
        sut.RegisterTapCommand.Execute(null);
        Assert.That(sut.IsDevConsoleVisible, Is.False);
    }

    [Test]
    public void Tabs_OpenOnPrivacy_AndSwitchToAbout()
    {
        var sut = CreateSut();
        Assert.That(sut.IsPrivacyTabSelected, Is.True);

        sut.ShowAboutCommand.Execute(null);

        Assert.Multiple(() =>
        {
            Assert.That(sut.IsAboutTabSelected, Is.True);
            Assert.That(sut.IsPrivacyTabSelected, Is.False);
        });
    }

    [Test]
    public async Task Load_ShowsTheBulletsOfTheLatestReleaseNotes()
    {
        var sut = CreateSut();
        _notes.ReadAsync(Arg.Any<CancellationToken>()).Returns("- Faster start\n- New About page\nnot a bullet");

        await sut.LoadCommand.ExecuteAsync(null);

        Assert.Multiple(() =>
        {
            Assert.That(sut.Changes, Is.EqualTo(new[] { "Faster start", "New About page" }));
            Assert.That(sut.HasNoChanges, Is.False);
            Assert.That(sut.Version, Is.EqualTo("2.3.4"));
        });
    }

    [Test]
    public async Task Load_ShowsNoChanges_WhenNotesAreMissingOrUnreadable()
    {
        var sut = CreateSut();
        _notes.ReadAsync(Arg.Any<CancellationToken>()).Returns<Task<string?>>(_ => throw new IOException("boom"));

        await sut.LoadCommand.ExecuteAsync(null);

        Assert.That(sut.HasNoChanges, Is.True);
    }

    [Test]
    public async Task AdaptPrivacySettings_ShowsNoTrackingMessage_WhenConsentFormIsUnavailable()
    {
        var sut = CreateSut();
        _consent.Current.Returns(ConsentSnapshot.Unresolved);
        _consent.GatherAsync(Arg.Any<CancellationToken>()).Returns(Task.FromResult(ConsentSnapshot.Unresolved));

        await sut.AdaptPrivacySettingsCommand.ExecuteAsync(null);

        Assert.That(sut.IsPrivacyUnavailableMessageVisible, Is.True);
    }

    [Test]
    public async Task AdaptPrivacySettings_ShowsNoMessage_WhenTheFlowWasShown()
    {
        var sut = CreateSut();
        _consent.Current.Returns(ConsentSnapshot.Unresolved with { IsResolved = true });
        _consent.ShowPrivacyOptionsAsync(Arg.Any<CancellationToken>()).Returns(Task.CompletedTask);

        await sut.AdaptPrivacySettingsCommand.ExecuteAsync(null);

        Assert.That(sut.IsPrivacyUnavailableMessageVisible, Is.False);
    }
}
