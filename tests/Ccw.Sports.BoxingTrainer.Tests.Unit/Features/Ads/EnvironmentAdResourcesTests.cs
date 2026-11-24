using System.Text.RegularExpressions;
using System.Xml.Linq;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Ads;

/// <summary>
/// Guards every place an AdMob id can live (CFGT-0020 resource files, BXT-14 sample-only policy). The Android and iOS
/// runtimes cannot run in a unit test, so this reads the files the build selects with CcwEnvironment and CcwStoreFlavor.
/// BXT-14: the AdMob account is unavailable (disabled for invalid traffic), so EVERY environment, store and platform
/// must carry exactly Google's published sample app id and the published sample ad unit id of the matching format
/// (interstitial, rewarded, banner). Sample ids can never serve, earn from or click real ads, so they cannot violate AdMob
/// policy. A placeholder, a unit of the wrong format or a real id fails here, and no AdMob id may appear in any source
/// file outside the allowed resource locations. When real ids are introduced this guard has to be changed on purpose.
/// </summary>
[TestFixture]
public sealed class EnvironmentAdResourcesTests
{
    private const string AndroidAppId = "ca-app-pub-3940256099942544~3347511713";
    private const string AndroidInterstitial = "ca-app-pub-3940256099942544/1033173712";
    private const string AndroidRewarded = "ca-app-pub-3940256099942544/5224354917";
    private const string AndroidBanner = "ca-app-pub-3940256099942544/9214589741";

    private const string IosAppId = "ca-app-pub-3940256099942544~1458002511";
    private const string IosInterstitial = "ca-app-pub-3940256099942544/4411468910";
    private const string IosRewarded = "ca-app-pub-3940256099942544/1712485313";
    private const string IosBanner = "ca-app-pub-3940256099942544/2934735716";

    private static readonly string[] AllPublishedSampleIds =
    [
        AndroidAppId, AndroidInterstitial, AndroidRewarded, AndroidBanner,
        IosAppId, IosInterstitial, IosRewarded, IosBanner,
    ];

    private static readonly string SourceRoot = Path.GetFullPath(Path.Combine(
        TestContext.CurrentContext.TestDirectory, "..", "..", "..", "..", "..", "src"));

    private static readonly string AndroidRoot = Path.Combine(
        SourceRoot, "Ccw.Sports.BoxingTrainer.Maui", "Platforms", "Android");

    private static readonly string IosRoot = Path.Combine(
        SourceRoot, "Ccw.Sports.BoxingTrainer.Maui", "Platforms", "iOS");

    private static Dictionary<string, string> ReadAndroidStrings(params string[] relativePath)
    {
        var path = Path.Combine([AndroidRoot, "Environments", .. relativePath]);
        Assert.That(File.Exists(path), Is.True, $"Missing resource file {path}");
        return XDocument.Load(path).Root!.Elements("string")
            .ToDictionary(e => (string)e.Attribute("name")!, e => e.Value);
    }

    private static Dictionary<string, string> ReadPlistStrings(string path)
    {
        Assert.That(File.Exists(path), Is.True, $"Missing plist {path}");
        var dict = XDocument.Load(path).Root!.Element("dict")!;
        var elements = dict.Elements().ToList();
        var values = new Dictionary<string, string>();
        for (var i = 0; i + 1 < elements.Count; i += 2)
            if (elements[i].Name == "key" && elements[i + 1].Name == "string")
                values[elements[i].Value] = elements[i + 1].Value;
        return values;
    }

    [TestCase("Dev", "dev")]
    [TestCase("Prod", "prod")]
    public void AndroidEnvironmentFile_DefinesNameAndTheSampleAppId_ForTheEnvironment(string environment, string expectedName)
    {
        var values = ReadAndroidStrings(environment, "values", "ccw_environment.xml");

        Assert.That(values["ccw_environment_name"], Is.EqualTo(expectedName));
        Assert.That(values["admob_app_id"], Is.EqualTo(AndroidAppId));
    }

    [Test]
    public void AndroidAdUnits_AreTheSampleUnitOfEachFormat_ForEveryEnvironmentAndStore(
        [Values("Dev", "Prod")] string environment,
        [Values("Google", "Samsung")] string store)
    {
        var values = ReadAndroidStrings(environment, store, "values", "ccw_ads.xml");

        Assert.That(values, Has.Count.EqualTo(3));
        Assert.That(values["ccw_admob_interstitial_unit"], Is.EqualTo(AndroidInterstitial));
        Assert.That(values["ccw_admob_widget_unlock_rewarded_unit"], Is.EqualTo(AndroidRewarded));
        Assert.That(values["ccw_admob_widget_settings_banner_unit"], Is.EqualTo(AndroidBanner));
    }

    [TestCase("Dev", "dev")]
    [TestCase("Prod", "prod")]
    public void IosConfiguration_HasTheSampleUnitOfEachFormat_ForTheEnvironment(string environment, string expectedName)
    {
        var values = ReadPlistStrings(Path.Combine(IosRoot, "Environments", environment, "Configuration.plist"));

        Assert.That(values["CcwEnvironment"], Is.EqualTo(expectedName));
        Assert.That(values["CcwAdMobInterstitial"], Is.EqualTo(IosInterstitial));
        Assert.That(values["CcwAdMobRewarded"], Is.EqualTo(IosRewarded));
        Assert.That(values["CcwAdMobBanner"], Is.EqualTo(IosBanner));
    }

    [Test]
    public void IosAppId_IsTheSampleAppId_InInfoPlistAndInTheComposedConstant()
    {
        var infoPlist = ReadPlistStrings(Path.Combine(IosRoot, "Info.plist"));
        var constantSource = File.ReadAllText(Path.Combine(
            SourceRoot, "Ccw.Sports.BoxingTrainer.CompositionRoot.iOS", "Configuration", "AdMobAdIds.cs"));

        Assert.That(infoPlist["GADApplicationIdentifier"], Is.EqualTo(IosAppId));
        Assert.That(constantSource, Does.Contain($"AppId = \"{IosAppId}\""),
            "AdMobAdIds.AppId must equal GADApplicationIdentifier in Info.plist");
    }

    [Test]
    public void EveryAdMobIdInTheSources_IsAPublishedGoogleSampleId()
    {
        var allowed = AllPublishedSampleIds.ToHashSet(StringComparer.Ordinal);
        var idPattern = new Regex(@"ca-app-pub-[A-Za-z0-9_~/]+", RegexOptions.Compiled, TimeSpan.FromSeconds(5));
        var separator = Path.DirectorySeparatorChar;
        var offenders = Directory.EnumerateFiles(SourceRoot, "*.*", SearchOption.AllDirectories)
            .Where(file => file.EndsWith(".cs", StringComparison.Ordinal)
                           || file.EndsWith(".xml", StringComparison.Ordinal)
                           || file.EndsWith(".plist", StringComparison.Ordinal)
                           || file.EndsWith(".csproj", StringComparison.Ordinal)
                           || file.EndsWith(".axml", StringComparison.Ordinal))
            .Where(file => !file.Contains($"{separator}obj{separator}") && !file.Contains($"{separator}bin{separator}"))
            .SelectMany(file => idPattern.Matches(File.ReadAllText(file))
                .Select(match => (file, id: match.Value)))
            .Where(hit => !allowed.Contains(hit.id))
            .Select(hit => $"{Path.GetRelativePath(SourceRoot, hit.file)}: {hit.id}")
            .ToList();

        Assert.That(offenders, Is.Empty, "Only Google's published sample AdMob ids are allowed while the AdMob account is unavailable (BXT-14).");
    }
}
