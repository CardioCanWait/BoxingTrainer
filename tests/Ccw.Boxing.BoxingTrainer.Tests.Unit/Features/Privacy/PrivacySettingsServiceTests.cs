using Ccw.Boxing.BoxingTrainer.Maui.UiServices.Privacy;
using Ccw.Foundation.Consent;
using NSubstitute;
using NUnit.Framework;

namespace Ccw.Boxing.BoxingTrainer.Tests.Unit.Features.Privacy;

/// <summary>
/// Guards the main screen's privacy entry: <see cref="PrivacySettingsService"/> must hand the
/// request to Foundation's <see cref="IConsentService"/> so the platform-specific privacy flow
/// (UMP form or the telemetry opt-out prompt) is the one that opens.
/// </summary>
[TestFixture]
public sealed class PrivacySettingsServiceTests
{
    [Test]
    public async Task OpenAsync_ShowsPrivacyOptionsThroughConsentService()
    {
        var consent = Substitute.For<IConsentService>();
        consent.ShowPrivacyOptionsAsync(Arg.Any<CancellationToken>()).Returns(Task.CompletedTask);
        var sut = new PrivacySettingsService(consent);

        await sut.OpenAsync();

        await consent.Received(1).ShowPrivacyOptionsAsync(Arg.Any<CancellationToken>());
    }
}
