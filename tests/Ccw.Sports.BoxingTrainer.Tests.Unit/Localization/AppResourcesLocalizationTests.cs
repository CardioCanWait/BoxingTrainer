using System.Globalization;
using Ccw.Sports.BoxingTrainer.Maui;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Localization;

/// <summary>Verifies localized application and Foundation prompt resources resolve for selected cultures and fallbacks.</summary>
[TestFixture]
public sealed class AppResourcesLocalizationTests
{
    [TearDown]
    public void TearDown()
    {
        AppResources.Culture = null;
    }

    [Test]
    public void PolishCulture_UsesPolishWhatsNewStrings()
    {
        AppResources.Culture = CultureInfo.GetCultureInfo("pl");

        Assert.That(AppResources.WhatsNewTitle, Is.EqualTo("Zobacz, co nowego"));
        Assert.That(AppResources.WhatsNewDismissButton, Is.EqualTo("Rozumiem"));
    }

    [Test]
    public void PolishCulture_UsesPolishHuaweiConsentStrings()
    {
        AppResources.Culture = CultureInfo.GetCultureInfo("pl");

        Assert.That(AppResources.HuaweiConsentTitle, Is.EqualTo("Reklamy i Twoje dane"));
        Assert.That(AppResources.HuaweiConsentAllow, Is.EqualTo("Zezwól"));
        Assert.That(AppResources.HuaweiConsentDeny, Is.EqualTo("Nie zezwalaj"));
    }

    [Test]
    public void EnglishRegionalCulture_FallsBackToNeutralResources()
    {
        AppResources.Culture = CultureInfo.GetCultureInfo("en-US");

        Assert.That(AppResources.MainPageHeading, Is.EqualTo("Drillio - Boxing Trainer"));
    }

    [Test]
    public void UnsupportedAliasCulture_FallsBackToSupportedParentCulture()
    {
        AppResources.Culture = CultureInfo.GetCultureInfo("no");

        Assert.That(AppResources.MainPageHeading, Is.EqualTo("Drillio - Boxing Trainer"));
    }

    [Test]
    public void SummaryCalledCombinationMarker_IsInvariantAcrossLocales()
    {
        var originalCulture = AppResources.Culture;
        try
        {
            AppResources.Culture = CultureInfo.GetCultureInfo("pl");
            var polish = AppResources.SummaryRepetitionCount;
            AppResources.Culture = CultureInfo.GetCultureInfo("ja");

            Assert.That(polish, Is.EqualTo("×{0}"));
            Assert.That(AppResources.SummaryRepetitionCount, Is.EqualTo(polish));
        }
        finally
        {
            AppResources.Culture = originalCulture;
        }
    }
}
