using System.Runtime.CompilerServices;
using System.Xml.Linq;
using NUnit.Framework;

namespace Ccw.Boxing.BoxingTrainer.Tests.Unit.Localization;

/// <summary>
/// Guards the Android per-app language setting: Android only offers the languages declared in the locale config
/// referenced by the manifest, so the config has to stay in sync with the cultures the app ships resources for.
/// </summary>
[TestFixture]
public sealed class AndroidLocaleConfigTests
{
    private static readonly XNamespace AndroidNs = "http://schemas.android.com/apk/res/android";

    [Test]
    public void LocaleConfig_ListsEnglishAndEverySupportedCulture()
    {
        var supported = File.ReadAllLines(MauiPath("Resources", "Strings", "supported-cultures.txt"))
            .Select(line => line.Trim())
            .Where(line => line.Length > 0)
            .Append("en")
            .Order(StringComparer.OrdinalIgnoreCase);

        var declared = XDocument.Load(MauiPath("Platforms", "Android", "Resources", "xml", "locales_config.xml"))
            .Descendants("locale")
            .Select(locale => (string?)locale.Attribute(AndroidNs + "name") ?? string.Empty)
            .Order(StringComparer.OrdinalIgnoreCase);

        Assert.That(declared, Is.EqualTo(supported));
    }

    [TestCase("Default")]
    [TestCase("AdMob")]
    [TestCase("Huawei")]
    public void Manifest_ReferencesTheLocaleConfig(string variant)
    {
        var application = XDocument.Load(MauiPath("Platforms", "Android", "Manifests", variant, "AndroidManifest.xml"))
            .Descendants("application")
            .Single();

        Assert.That((string?)application.Attribute(AndroidNs + "localeConfig"), Is.EqualTo("@xml/locales_config"));
    }

    private static string MauiPath(params string[] segments)
    {
        var repoRoot = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(ThisFile())!, "..", "..", ".."));
        return Path.Combine([repoRoot, "src", "Ccw.Boxing.BoxingTrainer.Maui", .. segments]);
    }

    private static string ThisFile([CallerFilePath] string path = "") => path;
}
