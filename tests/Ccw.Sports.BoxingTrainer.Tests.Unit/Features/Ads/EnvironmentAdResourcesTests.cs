using System.Xml.Linq;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Ads;

/// <summary>
/// Guards the per-environment and per-store Android resource files that replace hardcoded AdMob ids (CFGT-0020). The
/// Android runtime cannot run in a unit test, so this reads the XML the build selects with CcwEnvironment and
/// CcwStoreFlavor. BXT-14: the AdMob account is unavailable (disabled for invalid traffic), so EVERY environment and
/// store must carry only Google's published sample app id and sample ad unit ids, which can never serve, earn from or
/// click real ads and so cannot violate AdMob policy. When real ids are introduced this guard has to be changed on
/// purpose. Every variant must still define the same keys, and no id may be hardcoded in the Android sources.
/// </summary>
[TestFixture]
public sealed class EnvironmentAdResourcesTests
{
    private const string GoogleSamplePublisher = "ca-app-pub-3940256099942544";
    private const string GoogleSampleAppId = GoogleSamplePublisher + "~3347511713";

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
    public void EnvironmentFile_DefinesNameAndTheGoogleSampleAppId_ForTheEnvironment(string environment, string expectedName)
    {
        var values = ReadStrings(environment, "values", "ccw_environment.xml");

        Assert.That(values["ccw_environment_name"], Is.EqualTo(expectedName));
        Assert.That(values["admob_app_id"], Is.EqualTo(GoogleSampleAppId));
    }

    [Test]
    public void AdUnits_AreGoogleSampleIdsOnly_ForEveryEnvironmentAndStore(
        [Values("Dev", "Prod")] string environment,
        [Values("Google", "Samsung")] string store)
    {
        var values = ReadStrings(environment, store, "values", "ccw_ads.xml");

        Assert.That(values.Keys, Is.EquivalentTo(AdUnitKeys));
        Assert.That(values.Values, Has.All.StartWith(GoogleSamplePublisher + "/"));
    }

    [Test]
    public void AdMobIds_AreNotHardcodedInAndroidSources()
    {
        var sourceRoot = Path.GetFullPath(Path.Combine(AndroidRoot, "..", "..", ".."));
        var offenders = new[] { "Ccw.Sports.BoxingTrainer.CompositionRoot.Android", "Ccw.Sports.BoxingTrainer.Maui" }
            .SelectMany(project => Directory.EnumerateFiles(Path.Combine(sourceRoot, project), "*.*", SearchOption.AllDirectories))
            .Where(file => file.EndsWith(".cs", StringComparison.Ordinal) || file.EndsWith(".xml", StringComparison.Ordinal))
            .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}Environments{Path.DirectorySeparatorChar}"))
            .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")
                        && !file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"))
            .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}iOS{Path.DirectorySeparatorChar}"))
            .Where(file => File.ReadAllText(file).Contains(GoogleSamplePublisher, StringComparison.Ordinal))
            .ToList();

        Assert.That(offenders, Is.Empty, "AdMob ids must live only in Platforms/Android/Environments/.");
    }
}
