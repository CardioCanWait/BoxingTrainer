using System.Xml.Linq;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Ads;

/// <summary>
/// Guards the per-environment and per-store Android resource files that replace hardcoded AdMob ids (CFGT-0020). The
/// Android runtime cannot run in a unit test, so this reads the XML the build selects with CcwEnvironment and
/// CcwStoreFlavor and proves what matters: every variant defines the same keys, every environment uses the same real
/// AdMob app id (Google's consent SDK keys the privacy message and consent mode values by it; Google's shared sample app
/// id made Dev analytics consent impossible, CFGT-0022), Dev can only ever carry Google's sample AD UNIT ids (so a dev
/// build can never serve or click real ads), and the Samsung build owns separate ad units so AdMob reports its revenue
/// apart from Google Play inside the one AdMob app.
/// </summary>
[TestFixture]
public sealed class EnvironmentAdResourcesTests
{
    private const string GoogleSamplePublisher = "ca-app-pub-3940256099942544";
    private const string RealPublisher = "ca-app-pub-REPLACE_WITH_ADMOB_APP_ID";
    private const string RealAppId = RealPublisher + "~REPLACE";

    private static readonly string[] AdUnitKeys =
    [
        "ccw_admob_interstitial_unit",
        "ccw_admob_widget_unlock_rewarded_unit",
        "ccw_admob_widget_settings_banner_unit",
    ];

    private static readonly string AndroidRoot = Path.GetFullPath(Path.Combine(
        TestContext.CurrentContext.TestDirectory,
        "..", "..", "..", "..", "..",
        "src", "Ccw.Sports.BoxingTrainer.Maui", "Platforms", "Android"));

    private static Dictionary<string, string> ReadStrings(params string[] relativePath)
    {
        var path = Path.Combine([AndroidRoot, "Environments", .. relativePath]);
        Assert.That(File.Exists(path), Is.True, $"Missing resource file {path}");
        return XDocument.Load(path).Root!.Elements("string")
            .ToDictionary(e => (string)e.Attribute("name")!, e => e.Value);
    }

    [TestCase("Dev", "dev")]
    [TestCase("Prod", "prod")]
    public void EnvironmentFile_DefinesNameAndTheRealAppId_ForTheEnvironment(string environment, string expectedName)
    {
        var values = ReadStrings(environment, "values", "ccw_environment.xml");

        Assert.That(values["ccw_environment_name"], Is.EqualTo(expectedName));
        Assert.That(values["admob_app_id"], Is.EqualTo(RealAppId));
    }

    [Test]
    public void DevAppId_IsNeverGoogleSampleAppId_BecauseItBreaksConsentMode()
    {
        var values = ReadStrings("Dev", "values", "ccw_environment.xml");

        Assert.That(values["admob_app_id"], Does.Not.StartWith(GoogleSamplePublisher),
            "Google's shared sample app id makes UMP store UMP_consentModeValues=4444 and Dev analytics never turns on (CFGT-0022).");
    }

    [Test]
    public void DevAdUnits_AreGoogleSampleIdsOnly_ForEveryStore(
        [Values("Google", "Samsung")] string store)
    {
        var values = ReadStrings("Dev", store, "values", "ccw_ads.xml");

        Assert.That(values.Keys, Is.EquivalentTo(AdUnitKeys));
        Assert.That(values.Values, Has.All.StartWith(GoogleSamplePublisher + "/"));
    }

    [Test]
    public void ProdAdUnits_AreRealUnitsOfTheSameAdMobApp_ForEveryStore(
        [Values("Google", "Samsung")] string store)
    {
        var values = ReadStrings("Prod", store, "values", "ccw_ads.xml");

        Assert.That(values.Keys, Is.EquivalentTo(AdUnitKeys));
        Assert.That(values.Values, Has.All.StartWith(RealPublisher + "/"));
    }

    [Test]
    public void ProdSamsungAdUnits_DifferFromGoogleAdUnits_SoRevenueIsReportedPerStore()
    {
        var google = ReadStrings("Prod", "Google", "values", "ccw_ads.xml");
        var samsung = ReadStrings("Prod", "Samsung", "values", "ccw_ads.xml");

        foreach (var key in AdUnitKeys)
            Assert.That(samsung[key], Is.Not.EqualTo(google[key]), $"{key} must be a separate Samsung ad unit");
    }

    [Test]
    public void RealPublisherId_IsNotHardcodedInAndroidSources()
    {
        var sourceRoot = Path.GetFullPath(Path.Combine(AndroidRoot, "..", "..", ".."));
        var offenders = new[] { "Ccw.Sports.BoxingTrainer.CompositionRoot.Android", "Ccw.Sports.BoxingTrainer.Maui" }
            .SelectMany(project => Directory.EnumerateFiles(Path.Combine(sourceRoot, project), "*.*", SearchOption.AllDirectories))
            .Where(file => file.EndsWith(".cs", StringComparison.Ordinal) || file.EndsWith(".xml", StringComparison.Ordinal))
            .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}Environments{Path.DirectorySeparatorChar}"))
            .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")
                        && !file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"))
            .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}iOS{Path.DirectorySeparatorChar}"))
            .Where(file => File.ReadAllText(file).Contains(RealPublisher, StringComparison.Ordinal))
            .ToList();

        Assert.That(offenders, Is.Empty, "Real AdMob ids must live only in Platforms/Android/Environments/Prod/.");
    }
}
