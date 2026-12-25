using System.Text.RegularExpressions;
using System.Xml.Linq;
using Ccw.Sports.BoxingTrainer.Maui;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Architecture;

/// <summary>
/// Guards the template's platform startup topology so generated apps retain neutral
/// core wiring and SDK bootstraps select native provider registrations explicitly.
/// </summary>
[TestFixture]
public sealed class PlatformCompositionTopologyTests
{
    [TestCase("Android")]
    [TestCase("iOS")]
    public void PlatformProviders_AreOwnedByDedicatedCompositionRoot(string platform)
    {
        var root = ReadProject($"CompositionRoot.{platform}");
        Assert.That(root.Descendants("ProjectReference").Select(x => (string?)x.Attribute("Include")),
            Has.Some.Contains("BoxingTrainer.CompositionRoot.csproj"));
        var bootstrap = ReadSource($"Maui/Platforms/{platform}/MauiProgram.{platform}.cs");
        Assert.That(bootstrap, Does.Contain($"CompositionRoot.{platform}."));
        Assert.That(bootstrap, Does.Not.Contain("AddAdMobAds"));
        Assert.That(bootstrap, Does.Not.Contain("AddAppleReview"));
        Assert.That(bootstrap, Does.Not.Contain("AddGoogleReview"));
    }

    [TestCase("Android")]
    [TestCase("iOS")]
    public void PlatformRoot_RegistersAudioPlayerAndSessionPorts(string platform)
    {
        var source = ReadSource($"CompositionRoot.{platform}/PlatformCompositionExtensions.cs");
        Assert.That(source, Does.Contain("IAudioPlayerPort"));
        Assert.That(source, Does.Contain("IAudioSessionPort"));
        if (platform == "Android")
        {
            Assert.That(source, Does.Contain("IAppTaskRemovalPort"));
        }
    }

    [Test]
    public void NativeAudioAdapters_LiveInPlatformProjectsOnly()
    {
        var neutral = ReadSource("CompositionRoot/CompositionExtensions.cs");
        Assert.That(neutral, Does.Not.Contain("<IAudioPlayerPort"));
        Assert.That(neutral, Does.Not.Contain("<IAudioSessionPort"));
        Assert.That(neutral, Does.Not.Contain("<IAppTaskRemovalPort"));
    }

    [Test]
    public void NeutralRoot_HasNoNativeTargetsOrProviderDependencies()
    {
        var root = ReadProject("CompositionRoot");
        var targets = root.Descendants().Where(x => x.Name.LocalName is "TargetFramework" or "TargetFrameworks")
            .Select(x => x.Value).ToArray();
        Assert.That(targets, Is.EqualTo(new[] { "net10.0" }));
        var packages = root.Descendants("PackageReference")
            .Select(reference => (string?)reference.Attribute("Include")).ToArray();
        Assert.That(packages, Has.None.Contains(".Review."));
        Assert.That(packages, Has.None.Contains(".Ads."));
    }

    [Test]
    public void NativeAdapters_DoNotReferenceApplicationOrCompositionProjects()
    {
        var references = ReadProject("Maui.Android").Descendants("ProjectReference")
            .Select(reference => (string?)reference.Attribute("Include")).ToArray();
        Assert.That(references, Has.None.Contains("BoxingTrainer.Application"));
        Assert.That(references, Has.None.Contains("BoxingTrainer.CompositionRoot"));
        Assert.That(references, Has.None.Contains("BoxingTrainer.Maui.csproj"));
    }

    [Test]
    public void SharedStartup_RegistersPlatformOverridesAfterFoundationDefaults()
    {
        var startup = ReadSource("Maui/MauiProgram.cs");
        var defaults = startup.IndexOf("builder.Services.AddFoundationAndLanguageServices(", StringComparison.Ordinal);
        var platform = startup.IndexOf("RegisterPlatformProviders(builder.Services)", StringComparison.Ordinal);
        var application = startup.IndexOf("builder.Services.AddAppHeadServices()", StringComparison.Ordinal);
        Assert.That(defaults, Is.GreaterThanOrEqualTo(0));
        Assert.That(platform, Is.GreaterThan(defaults));
        Assert.That(application, Is.GreaterThan(platform));
        Assert.That(startup, Does.Contain("builder.UseMauiCommunityToolkit();"));
    }

    [Test]
    public void HuaweiFlavor_ReplacesNoOpConsentAndDeclaresAudienceTags()
    {
        var source = ReadSource("CompositionRoot.Android/PlatformCompositionExtensions.cs");
        Assert.That(source, Does.Contain("Consent.Huawei.HuaweiConsentProvider"));
        Assert.That(source, Does.Contain("AndroidDeviceRegion.Get"));
        Assert.That(source, Does.Contain("TagForChildProtection: false"));
        Assert.That(source, Does.Contain("TagForUnderAgeOfPromise: false"));
        var packages = ReadProject("CompositionRoot.Android").Descendants("ItemGroup")
            .Where(group => ((string?)group.Attribute("Condition"))?.Contains("'$(CcwStoreFlavor)' == 'Huawei'") == true)
            .SelectMany(group => group.Descendants("PackageReference"))
            .Select(reference => (string?)reference.Attribute("Include")).ToArray();
        Assert.That(packages, Does.Contain("CardioCanWait.Foundation.Consent.Huawei"));
        Assert.That(packages, Does.Contain("CardioCanWait.Foundation.Consent.Huawei.Android"));
    }

    [Test]
    public void HuaweiFlavor_RegistersRemoteConfigOnly()
    {
        var source = ReadSource("CompositionRoot.Android/PlatformCompositionExtensions.cs");
        Assert.That(source, Does.Contain("HuaweiRemoteConfigCompositionExtensions.AddHuaweiRemoteConfig"));
        Assert.That(source, Does.Not.Contain("Telemetry.Huawei"));
        var project = ReadProject("CompositionRoot.Android");
        var huaweiPackages = project.Descendants("ItemGroup")
            .Where(group => ((string?)group.Attribute("Condition")) == "'$(CcwStoreFlavor)' == 'Huawei'")
            .SelectMany(group => group.Descendants("PackageReference"))
            .Select(reference => (string?)reference.Attribute("Include")).ToArray();
        Assert.That(huaweiPackages, Has.None.Contain("Telemetry.Huawei"));
        Assert.That(huaweiPackages, Does.Contain("CardioCanWait.Foundation.RemoteConfig.Huawei.Android"));
        var otherPackages = project.Descendants("ItemGroup")
            .Where(group => ((string?)group.Attribute("Condition"))?.Contains("'$(CcwStoreFlavor)' == 'Huawei'") != true)
            .SelectMany(group => group.Descendants("PackageReference"))
            .Select(reference => (string?)reference.Attribute("Include")).ToArray();
        Assert.That(otherPackages, Has.None.Contain("Huawei.Android"));
    }

    [Test]
    public void AppleAdMobFlavor_RegistersFirebaseRemoteConfig()
    {
        var source = ReadSource("CompositionRoot.iOS/PlatformCompositionExtensions.cs");
        Assert.That(source, Does.Contain("FirebaseRemoteConfigCompositionExtensions.AddFirebaseRemoteConfig"));
        var project = ReadProject("CompositionRoot.iOS");
        var packages = project.Descendants("ItemGroup")
            .Where(group => ((string?)group.Attribute("Condition"))?.Contains("'$(CcwStoreFlavor)' == 'Apple'") == true)
            .SelectMany(group => group.Descendants("PackageReference"))
            .Select(reference => (string?)reference.Attribute("Include")).ToArray();
        Assert.That(packages, Does.Contain("CardioCanWait.Foundation.RemoteConfig.Firebase.iOS"));
    }

    [Test]
    public void HuaweiAgConnectConfig_IsGitIgnoredAndPackagedOnlyForHuawei()
    {
        var ignore = File.ReadAllText(Path.Combine(RepositoryRoot, ".gitignore"));
        Assert.That(ignore, Does.Contain("huawei/**/agconnect-services.json"));

        var csprojText = File.ReadAllText(Path.Combine(RepositoryRoot, "src", "Ccw.Sports.BoxingTrainer.Maui", "Ccw.Sports.BoxingTrainer.Maui.csproj"));
        var group = XDocument.Parse(csprojText).Descendants("ItemGroup")
            .Single(g => g.Descendants("AndroidAsset").Any(a => ((string?)a.Attribute("Include"))?.Contains("agconnect-services.json") == true));

        var condition = (string?)group.Attribute("Condition");
        Assert.That(condition, Does.Contain("net10.0-android"));
        Assert.That(condition, Does.Contain("'$(CcwStoreFlavor)' == 'Huawei'"));
        Assert.That(condition, Does.Contain("Exists("));
    }

    [Test]
    public void AndroidLifecycle_ServiceLookupsAreNullSafe()
    {
        var mainActivity = ReadSource("Maui/Platforms/Android/MainActivity.cs");
        var notifications = ReadSource("Maui.Android/Features/Notifications/AndroidNotificationLifecycle.cs");

        Assert.Multiple(() =>
        {
            Assert.That(mainActivity, Does.Contain("?.Services?.GetService<"));
            Assert.That(mainActivity, Does.Not.Contain("?.Services.GetService<"));
            Assert.That(notifications, Does.Contain("?.Services?.GetService<"));
            Assert.That(notifications, Does.Not.Contain("?.Services.GetService<"));
        });
    }

    [TestCase("Maui/Platforms/iOS/MauiProgram.iOS.cs")]
    public void PlatformLifecycle_ServiceLookupsGuardTheProvider(string path)
    {
        var source = ReadSource(path);
        var unguardedLookup = Regex.IsMatch(source,
            @"\bIPlatformApplication\s*\.\s*Current\s*(?:\?\s*)?\.\s*Services\s*\.\s*(?:GetService|GetRequiredService)\s*(?:<|\()",
            RegexOptions.NonBacktracking);
        Assert.That(unguardedLookup, Is.False, $"Guard the MAUI service provider before resolving services in {path}.");
    }

    private static XDocument ReadProject(string suffix)
    {
        var path = Path.Combine(RepositoryRoot, "src", $"Ccw.Sports.BoxingTrainer.{suffix}", $"Ccw.Sports.BoxingTrainer.{suffix}.csproj");
        Assert.That(File.Exists(path), Is.True, $"Missing composition project: {path}");
        return XDocument.Load(path);
    }

    private static string ReadSource(string path) => File.ReadAllText(Path.Combine(
        RepositoryRoot, "src", "Ccw.Sports.BoxingTrainer." + path));

    private static string RepositoryRoot => Path.GetFullPath(Path.Combine(
        TestContext.CurrentContext.TestDirectory, "..", "..", "..", "..", ".."));
}
