using System.Text.RegularExpressions;
using System.Xml.Linq;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Ads;

/// <summary>
/// Guards environment and store selection for AdMob ids. Dev uses Google's published test ids; Android Prod uses
/// registered Google Play, Samsung, and Apple ids.
/// The runtime builds cannot run in this unit test, so it reads the selected resource files directly.
/// </summary>
[TestFixture]
public sealed class EnvironmentAdResourcesTests
{
    private const string AndroidAppId = "ca-app-pub-3940256099942544~3347511713";
    private const string AndroidInterstitial = "ca-app-pub-3940256099942544/1033173712";
    private const string AndroidRewarded = "ca-app-pub-3940256099942544/5224354917";
    private const string AndroidBanner = "ca-app-pub-3940256099942544/9214589741";
    private const string GoogleAppId = "ca-app-pub-3830541573761300~9449438891";
    private const string GoogleWorkoutInterstitial = "ca-app-pub-3830541573761300/9876135687";
    private const string GoogleWorkoutBanner = "ca-app-pub-3830541573761300/4467382987";
    private const string SamsungWorkoutInterstitial = "ca-app-pub-3830541573761300/3035395167";
    private const string SamsungWorkoutBanner = "ca-app-pub-3830541573761300/1997645668";

    private const string IosAppId = "ca-app-pub-3830541573761300~1865270375";
    private const string IosWorkoutInterstitial = "ca-app-pub-3830541573761300/8806596598";
    private const string IosWorkoutBanner = "ca-app-pub-3830541573761300/8486519049";
    private const string IosSampleAppId = "ca-app-pub-3940256099942544~1458002511";
    private const string IosInterstitial = "ca-app-pub-3940256099942544/4411468910";
    private const string IosRewarded = "ca-app-pub-3940256099942544/1712485313";
    private const string IosBanner = "ca-app-pub-3940256099942544/2934735716";

    private static readonly string[] AllApprovedAdMobIds =
    [
        AndroidAppId, AndroidInterstitial, AndroidRewarded, AndroidBanner,
        IosSampleAppId, IosInterstitial, IosRewarded, IosBanner,
        GoogleAppId, GoogleWorkoutInterstitial, GoogleWorkoutBanner,
        SamsungWorkoutInterstitial, SamsungWorkoutBanner, IosAppId, IosWorkoutInterstitial, IosWorkoutBanner,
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
    public void AndroidEnvironmentFile_DefinesNameAndTheConfiguredAppId_ForTheEnvironment(string environment, string expectedName)
    {
        var values = ReadAndroidStrings(environment, "values", "ccw_environment.xml");

        Assert.That(values["ccw_environment_name"], Is.EqualTo(expectedName));
        Assert.That(values["admob_app_id"], Is.EqualTo(environment == "Dev" ? AndroidAppId : GoogleAppId));
    }

    [Test]
    public void AndroidAdUnits_UseTestOrStoreSpecificUnits(
        [Values("Dev", "Prod")] string environment,
        [Values("Google", "Samsung")] string store)
    {
        var values = ReadAndroidStrings(environment, store, "values", "ccw_ads.xml");

        Assert.That(values, Has.Count.EqualTo(5));
        Assert.That(values["ccw_admob_interstitial_unit"], Is.EqualTo(AndroidInterstitial));
        Assert.That(values["ccw_admob_widget_unlock_rewarded_unit"], Is.EqualTo(AndroidRewarded));
        Assert.That(values["ccw_admob_widget_settings_banner_unit"], Is.EqualTo(AndroidBanner));
        var workoutInterstitial = environment == "Dev"
            ? AndroidInterstitial
            : store == "Samsung" ? SamsungWorkoutInterstitial : GoogleWorkoutInterstitial;
        var workoutBanner = environment == "Dev"
            ? AndroidBanner
            : store == "Samsung" ? SamsungWorkoutBanner : GoogleWorkoutBanner;
        Assert.That(values["ccw_admob_workout_complete_interstitial_unit"], Is.EqualTo(workoutInterstitial));
        Assert.That(values["ccw_admob_workout_rest_banner_unit"], Is.EqualTo(workoutBanner));
    }

    [TestCase("Dev", "dev")]
    [TestCase("Prod", "prod")]
    public void IosConfiguration_UsesAppleUnitsForProductionAndTestUnitsForDevelopment(string environment, string expectedName)
    {
        var values = ReadPlistStrings(Path.Combine(IosRoot, "Environments", environment, "Configuration.plist"));

        Assert.That(values["CcwEnvironment"], Is.EqualTo(expectedName));
        Assert.That(values["CcwAdMobInterstitial"], Is.EqualTo(IosInterstitial));
        Assert.That(values["CcwAdMobRewarded"], Is.EqualTo(IosRewarded));
        Assert.That(values["CcwAdMobBanner"], Is.EqualTo(IosBanner));
        Assert.That(values["CcwAdMobWorkoutCompleteInterstitial"], Is.EqualTo(environment == "Dev" ? IosInterstitial : IosWorkoutInterstitial));
        Assert.That(values["CcwAdMobRestBanner"], Is.EqualTo(environment == "Dev" ? IosBanner : IosWorkoutBanner));
    }

    [Test]
    public void IosAppId_IsTheRegisteredAppId_InInfoPlistAndInTheComposedConstant()
    {
        var infoPlist = ReadPlistStrings(Path.Combine(IosRoot, "Info.plist"));
        var constantSource = File.ReadAllText(Path.Combine(
            SourceRoot, "Ccw.Sports.BoxingTrainer.CompositionRoot.iOS", "Configuration", "AdMobAdIds.cs"));

        Assert.That(infoPlist["GADApplicationIdentifier"], Is.EqualTo(IosAppId));
        Assert.That(constantSource, Does.Contain($"AppId = \"{IosAppId}\""),
            "AdMobAdIds.AppId must equal GADApplicationIdentifier in Info.plist");
    }

    [Test]
    public void WorkoutAds_AreRegisteredForAndroidAndIosAndTheRestViewUsesTheBannerSlot()
    {
        var androidComposition = File.ReadAllText(Path.Combine(
            SourceRoot, "Ccw.Sports.BoxingTrainer.CompositionRoot.Android", "PlatformCompositionExtensions.cs"));
        var iosComposition = File.ReadAllText(Path.Combine(
            SourceRoot, "Ccw.Sports.BoxingTrainer.CompositionRoot.iOS", "PlatformCompositionExtensions.cs"));
        var restView = File.ReadAllText(Path.Combine(
            SourceRoot, "Ccw.Sports.BoxingTrainer.Maui", "Features", "ActiveWorkout", "Views", "ActiveWorkoutPage.xaml"));

        foreach (var composition in new[] { androidComposition, iosComposition })
        {
            Assert.That(composition, Does.Contain("AdSlots.WorkoutComplete"));
            Assert.That(composition, Does.Contain("AdSlots.WorkoutRest"));
            Assert.That(composition, Does.Contain("WorkoutRestBanner"));
        }

        Assert.That(restView, Does.Contain("SlotKey=\"{x:Static root:AdSlots.WorkoutRest}\""));
    }

    [Test]
    public void EveryAdMobIdInTheSources_IsAnApprovedTestOrRegisteredId()
    {
        var allowed = AllApprovedAdMobIds.ToHashSet(StringComparer.Ordinal);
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

        Assert.That(offenders, Is.Empty, "Every AdMob identifier must be a known test or registered app/unit id.");
    }
}
