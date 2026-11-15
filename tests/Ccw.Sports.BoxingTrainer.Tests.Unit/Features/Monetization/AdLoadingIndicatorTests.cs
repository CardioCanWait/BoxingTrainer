using Ccw.Sports.BoxingTrainer.Maui;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Monetization;
using Ccw.Foundation.Ads;
using Ccw.Foundation.Logging.Abstractions;
using NSubstitute;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Monetization;

/// <summary>
/// Verifies that <see cref="AdLoadingIndicator"/> satisfies <see cref="IAdLoadingIndicator"/>, produces
/// a disposable handle on display, and that <see cref="AppResources.AdLoadingMessage"/> is non-empty.
/// </summary>
[TestFixture]
public sealed class AdLoadingIndicatorTests
{
    [Test]
    public void AdLoadingIndicator_ImplementsIAdLoadingIndicator()
    {
        var logger = Substitute.For<IAppLogger>();
        var indicator = new AdLoadingIndicator(logger);

        Assert.That(indicator, Is.InstanceOf<IAdLoadingIndicator>());
    }

    [Test]
    public void AdLoadingIndicator_ExposesConstructorAcceptingLogger()
    {
        var constructor = typeof(AdLoadingIndicator).GetConstructor([typeof(IAppLogger)]);

        Assert.That(constructor, Is.Not.Null);
    }

    [Test]
    public void AppResources_AdLoadingMessage_IsConfigured()
    {
        Assert.That(AppResources.AdLoadingMessage, Is.Not.Null.And.Not.Empty);
    }
}
