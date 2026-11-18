using System.Globalization;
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
/// the tabs switch (a history request from What's new opens About once), the release-notes history is listed newest first, and "Adapt privacy settings" shows the "no tracking" message exactly when the consent form cannot be shown.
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
        return new AboutPrivacyViewModel(new AboutService(installed, _notes, logger), privacy, null!, Substitute.For<IAppNavigationService>(), logger);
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
    public async Task Load_ShowsEveryRelease_NewestFirst_UnderItsVersionThenDate()
    {
        var sut = CreateSut();
        _notes.ReadEntriesAsync(Arg.Any<CancellationToken>()).Returns(new List<ReleaseNotesEntry>
        {
            new("2.3.4", new DateOnly(2026, 11, 5), "- Faster start\n- New About page\nnot a bullet"),
            new("2.1.1106", new DateOnly(2026, 10, 1), "- First release"),
        });

        await sut.LoadCommand.ExecuteAsync(null);

        Assert.Multiple(() =>
        {
            Assert.That(sut.Releases.Select(r => r.ReleaseLine), Is.EqualTo(new[]
            {
                ReleaseNotesFormatting.FormatReleaseLine(new ReleaseNotesEntry("2.3.4", new DateOnly(2026, 11, 5), ""), CultureInfo.CurrentCulture),
                ReleaseNotesFormatting.FormatReleaseLine(new ReleaseNotesEntry("2.1.1106", new DateOnly(2026, 10, 1), ""), CultureInfo.CurrentCulture),
            }));
            Assert.That(sut.Releases[0].ReleaseLine, Does.StartWith("2.3.4"));
            Assert.That(sut.Releases[0].Bullets, Is.EqualTo(new[] { "Faster start", "New About page" }));
            Assert.That(sut.Releases[1].Bullets, Is.EqualTo(new[] { "First release" }));
            Assert.That(sut.HasNoChanges, Is.False);
            Assert.That(sut.Version, Is.EqualTo("2.3.4"));
        });
    }

    [Test]
    public async Task Load_ShowsNoChanges_WhenNotesAreMissingOrUnreadable()
    {
        var sut = CreateSut();
        _notes.ReadEntriesAsync(Arg.Any<CancellationToken>())
            .Returns<Task<IReadOnlyList<ReleaseNotesEntry>>>(_ => throw new IOException("boom"));

        await sut.LoadCommand.ExecuteAsync(null);

        Assert.That(sut.HasNoChanges, Is.True);
    }

    [Test]
    public void Visit_RequestedFromWhatsNew_OpensOnTheAboutTabOnce()
    {
        var sut = CreateSut();

        ((IQueryAttributable)sut).ApplyQueryAttributes(new Dictionary<string, object>
        {
            [AboutPrivacyViewModel.TabQueryKey] = AboutPrivacyViewModel.AboutTabQueryValue,
        });
        sut.ResetCommand.Execute(null);
        Assert.That(sut.IsAboutTabSelected, Is.True, "the history request opens the About tab");

        sut.ResetCommand.Execute(null);
        Assert.That(sut.IsPrivacyTabSelected, Is.True, "a later visit opens on Privacy again");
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
    public async Task AdaptPrivacySettings_ShowsNoTrackingMessage_WhenConsentIsResolvedButTheFormCouldNotBeShown()
    {
        var sut = CreateSut();
        _consent.Current.Returns(ConsentSnapshot.Unresolved with { IsResolved = true });
        _consent.ShowPrivacyOptionsAsync(Arg.Any<CancellationToken>()).Returns(Task.FromResult(false));

        await sut.AdaptPrivacySettingsCommand.ExecuteAsync(null);

        Assert.That(sut.IsPrivacyUnavailableMessageVisible, Is.True);
    }

    [Test]
    public async Task AdaptPrivacySettings_ShowsNoMessage_WhenTheFlowWasShown()
    {
        var sut = CreateSut();
        _consent.Current.Returns(ConsentSnapshot.Unresolved with { IsResolved = true });
        _consent.ShowPrivacyOptionsAsync(Arg.Any<CancellationToken>()).Returns(Task.FromResult(true));

        await sut.AdaptPrivacySettingsCommand.ExecuteAsync(null);

        Assert.That(sut.IsPrivacyUnavailableMessageVisible, Is.False);
    }
}
