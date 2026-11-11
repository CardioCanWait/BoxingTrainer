using System.Runtime.CompilerServices;
using System.Xml.Linq;
using NUnit.Framework;

namespace Ccw.Boxing.BoxingTrainer.Tests.Unit.Localization;

/// <summary>
/// Guards the per-store Android manifests (Default, AdMob, Huawei) under Platforms/Android/Manifests. The Huawei and
/// Default builds must stay free of Google Mobile Services declarations (so they install and pass review on GMS-free
/// devices), Huawei must declare AppGallery package visibility, AdMob must carry its ads declarations, and all variants
/// must otherwise stay identical so the manifests do not drift apart.
/// </summary>
[TestFixture]
public sealed class AndroidManifestVariantTests
{
    private static readonly XNamespace AndroidNs = "http://schemas.android.com/apk/res/android";
    private static readonly XNamespace ToolsNs = "http://schemas.android.com/tools";

    private const string GmsPrefix = "com.google.android.gms.";
    private const string AdIdPermission = "com.google.android.gms.permission.AD_ID";

    [TestCase("Default")]
    [TestCase("Huawei")]
    public void GmsFreeVariant_DeclaresNoGoogleMobileServicesMetadataOrPermissions(string variant)
    {
        var manifest = Load(variant);

        var gmsNames = manifest.Descendants()
            .Where(element => element.Name.LocalName is "meta-data" or "uses-permission")
            // A tools:node="remove" entry strips a library declaration from the merged manifest; it declares nothing itself.
            .Where(element => (string?)element.Attribute(ToolsNs + "node") != "remove")
            .Select(element => (string?)element.Attribute(AndroidNs + "name") ?? string.Empty)
            .Where(name => name.StartsWith(GmsPrefix, StringComparison.Ordinal))
            .ToList();

        Assert.That(gmsNames, Is.Empty);
    }

    [Test]
    public void Huawei_RemovesGoogleAdIdPermissionMergedFromHmsLibraries()
    {
        var removals = Load("Huawei").Root!.Elements("uses-permission")
            .Where(element => (string?)element.Attribute(ToolsNs + "node") == "remove")
            .Select(element => (string?)element.Attribute(AndroidNs + "name"));

        Assert.That(removals, Does.Contain(AdIdPermission));
    }

    [Test]
    public void Huawei_Application_ReplacesAllowBackupFromHmsLibraries()
    {
        var application = Load("Huawei").Root!.Element("application")!;

        Assert.That((string?)application.Attribute(ToolsNs + "replace"), Is.EqualTo("android:allowBackup"));
    }

    [Test]
    public void Huawei_DeclaresAppGalleryPackageQuery()
    {
        var queriedPackages = Load("Huawei").Root!
            .Elements("queries")
            .Elements("package")
            .Select(package => (string?)package.Attribute(AndroidNs + "name"));

        Assert.That(queriedPackages, Does.Contain("com.huawei.appmarket"));
    }

    [Test]
    public void AdMob_DeclaresApplicationIdMetadataAndAdIdPermission()
    {
        var manifest = Load("AdMob");

        var metaData = manifest.Descendants("meta-data")
            .Select(element => (string?)element.Attribute(AndroidNs + "name"));

        Assert.Multiple(() =>
        {
            Assert.That(metaData, Does.Contain("com.google.android.gms.ads.APPLICATION_ID"));
            Assert.That(Permissions(manifest), Does.Contain(AdIdPermission));
        });
    }

    [TestCase("AdMob")]
    [TestCase("Huawei")]
    public void Variant_SharesBaselinePermissionsWithDefault(string variant)
    {
        var baseline = Permissions(Load("Default")).Order(StringComparer.Ordinal);
        var actual = Permissions(Load(variant))
            .Where(permission => permission != AdIdPermission)
            .Order(StringComparer.Ordinal);

        Assert.That(actual, Is.EqualTo(baseline));
    }

    [TestCase("AdMob")]
    [TestCase("Huawei")]
    public void Variant_SharesApplicationAttributesWithDefault(string variant)
    {
        var baseline = ApplicationAttributes(Load("Default"));

        Assert.That(ApplicationAttributes(Load(variant)), Is.EqualTo(baseline));
    }

    [Test]
    public void Csproj_DeclaresExpectedManifestVariantSelectionConditions()
    {
        var proj = XDocument.Load(MauiPath("Ccw.Boxing.BoxingTrainer.Maui.csproj"));
        var propertyGroups = proj.Descendants("PropertyGroup")
            .Where(pg => pg.Element("AndroidManifest") is not null)
            .ToList();

        var manifests = propertyGroups
            .ToDictionary(
                pg => (string?)pg.Attribute("Condition") ?? string.Empty,
                pg => (string)pg.Element("AndroidManifest")!);

        Assert.Multiple(() =>
        {
            Assert.That(manifests.Values, Does.Contain("Platforms/Android/Manifests/Default/AndroidManifest.xml"));
            Assert.That(manifests.Values, Does.Contain("Platforms/Android/Manifests/AdMob/AndroidManifest.xml"));
            Assert.That(manifests.Values, Does.Contain("Platforms/Android/Manifests/Huawei/AndroidManifest.xml"));

            var admobCondition = manifests.First(kv => kv.Value.Contains("AdMob")).Key;
            Assert.That(admobCondition, Does.Contain("CcwAdsMode") & Does.Contain("AdMob"));

            var huaweiCondition = manifests.First(kv => kv.Value.Contains("Huawei")).Key;
            Assert.That(huaweiCondition, Does.Contain("CcwStoreFlavor") & Does.Contain("Huawei"));
        });
    }

    private static IEnumerable<string> Permissions(XDocument manifest) =>
        manifest.Root!.Elements("uses-permission")
            .Select(element => (string?)element.Attribute(AndroidNs + "name") ?? string.Empty);

    private static IEnumerable<KeyValuePair<string, string>> ApplicationAttributes(XDocument manifest) =>
        manifest.Root!.Element("application")!.Attributes()
            // tools:* attributes are manifest-merger instructions, not application attributes.
            .Where(attribute => !attribute.IsNamespaceDeclaration && attribute.Name.Namespace != ToolsNs)
            .Select(attribute => KeyValuePair.Create(attribute.Name.ToString(), attribute.Value))
            .OrderBy(pair => pair.Key, StringComparer.Ordinal);

    private static XDocument Load(string variant) =>
        XDocument.Load(MauiPath("Platforms", "Android", "Manifests", variant, "AndroidManifest.xml"));

    private static string MauiPath(params string[] segments)
    {
        var repoRoot = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(ThisFile())!, "..", "..", ".."));
        return Path.Combine([repoRoot, "src", "Ccw.Boxing.BoxingTrainer.Maui", .. segments]);
    }

    private static string ThisFile([CallerFilePath] string path = "") => path;
}
