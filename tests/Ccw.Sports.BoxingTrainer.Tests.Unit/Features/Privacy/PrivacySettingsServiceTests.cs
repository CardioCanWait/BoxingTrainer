using Ccw.Sports.BoxingTrainer.Maui.UiServices.Privacy;
using Ccw.Foundation.Consent;
using NSubstitute;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Privacy;

/// <summary>
/// Guards the About &amp; Privacy page's "Adapt privacy settings" entry: <see cref="PrivacySettingsService"/> must hand the
/// request to Foundation's <see cref="IConsentService"/> so the platform-specific privacy flow (UMP form or the telemetry
/// opt-out prompt) is the one that opens, and must report false, without showing anything, when the consent state never
/// resolves (for example because the ad provider's consent form cannot be loaded).
/// </summary>
[TestFixture]
public sealed class PrivacySettingsServiceTests
{
    private static readonly ConsentSnapshot Resolved = ConsentSnapshot.Unresolved with { IsResolved = true };

    [Test]
    public async Task OpenAsync_ShowsPrivacyOptionsThroughConsentService_WhenConsentIsResolved()
    {
        var consent = Substitute.For<IConsentService>();
        consent.Current.Returns(Resolved);
        consent.ShowPrivacyOptionsAsync(Arg.Any<CancellationToken>()).Returns(Task.FromResult(true));
        var sut = new PrivacySettingsService(consent);

        var shown = await sut.OpenAsync();

        Assert.That(shown, Is.True);
        await consent.Received(1).ShowPrivacyOptionsAsync(Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task OpenAsync_ReturnsFalseWithoutShowingAnything_WhenConsentNeverResolves()
    {
        var consent = Substitute.For<IConsentService>();
        consent.Current.Returns(ConsentSnapshot.Unresolved);
        consent.GatherAsync(Arg.Any<CancellationToken>()).Returns(call => Task.Delay(Timeout.Infinite, call.Arg<CancellationToken>()).ContinueWith(_ => ConsentSnapshot.Unresolved, TaskContinuationOptions.OnlyOnCanceled));
        var sut = new PrivacySettingsService(consent, TimeSpan.FromMilliseconds(50));

        var shown = await sut.OpenAsync();

        Assert.That(shown, Is.False);
        await consent.DidNotReceive().ShowPrivacyOptionsAsync(Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task OpenAsync_ShowsPrivacyOptions_WhenGatheringResolvesTheState()
    {
        var consent = Substitute.For<IConsentService>();
        consent.Current.Returns(ConsentSnapshot.Unresolved, Resolved);
        consent.GatherAsync(Arg.Any<CancellationToken>()).Returns(Resolved);
        consent.ShowPrivacyOptionsAsync(Arg.Any<CancellationToken>()).Returns(Task.FromResult(true));
        var sut = new PrivacySettingsService(consent);

        var shown = await sut.OpenAsync();

        Assert.That(shown, Is.True);
        await consent.Received(1).ShowPrivacyOptionsAsync(Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task OpenAsync_ReturnsFalse_WhenConsentIsResolvedButNeitherTheFormNorThePromptCouldBeShown()
    {
        var consent = Substitute.For<IConsentService>();
        consent.Current.Returns(Resolved);
        consent.ShowPrivacyOptionsAsync(Arg.Any<CancellationToken>()).Returns(Task.FromResult(false));
        var sut = new PrivacySettingsService(consent);

        var shown = await sut.OpenAsync();

        Assert.That(shown, Is.False, "the page must be able to tell the user that nothing could be shown");
    }
}
