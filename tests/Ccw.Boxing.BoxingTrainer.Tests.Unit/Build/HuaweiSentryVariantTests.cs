using System.Runtime.CompilerServices;
using System.Xml.Linq;
using NUnit.Framework;

namespace Ccw.Boxing.BoxingTrainer.Tests.Unit.Build;

/// <summary>
/// Guards the variant boundary of the Huawei crash reporting (Sentry): the package reference and the DSN asset may exist only
/// in builds of the Huawei store flavor with the Huawei ads mode, because that is the only combination whose composition root
/// registers the provider; Google, Samsung and iOS builds must not contain Sentry or its DSN. The DSN file itself must stay
/// git-ignored. The Huawei artifact validator separately checks the real restore graph and merged manifest for GMS/Firebase.
/// </summary>
[TestFixture]
public sealed class HuaweiSentryVariantTests
{
    private const string StoreHuawei = "'$(CcwStoreFlavor)' == 'Huawei'";
    private const string AdsHuawei = "'$(CcwAdsMode)' == 'Huawei'";

    [Test]
    public void SentryPackageReference_ExistsOnlyUnderHuaweiStoreAndHuaweiAdsConditions()
    {
        var sentryReferences = AllProjectFiles()
            .SelectMany(file => XDocument.Load(file).Descendants("PackageReference")
                .Where(reference => ((string?)reference.Attribute("Include") ?? string.Empty).Contains("Sentry", StringComparison.OrdinalIgnoreCase))
                .Select(reference => (File: Path.GetFileName(file), Condition: (string?)reference.Parent!.Attribute("Condition") ?? string.Empty)))
            .ToList();

        Assert.That(sentryReferences, Is.Not.Empty, "The Huawei build must reference the Sentry provider package.");
        Assert.Multiple(() =>
        {
            foreach (var (file, condition) in sentryReferences)
            {
                Assert.That(file, Is.EqualTo("Ccw.Boxing.BoxingTrainer.CompositionRoot.Android.csproj"));
                Assert.That(condition, Does.Contain(StoreHuawei).And.Contain(AdsHuawei), $"{file}: Sentry reference is not limited to the Huawei variant.");
            }
        });
    }

    [Test]
    public void DsnAsset_IsPackagedOnlyForHuaweiStoreWithHuaweiAdsMode()
    {
        var project = XDocument.Load(Path.Combine(SrcRoot(), "Ccw.Boxing.BoxingTrainer.Maui", "Ccw.Boxing.BoxingTrainer.Maui.csproj"));
        var dsnGroups = project.Descendants("AndroidAsset")
            .Where(asset => ((string?)asset.Attribute("Include") ?? string.Empty).EndsWith("sentry-dsn.txt", StringComparison.Ordinal))
            .Select(asset => (string?)asset.Parent!.Attribute("Condition") ?? string.Empty)
            .ToList();

        Assert.That(dsnGroups, Has.Count.EqualTo(1));
        Assert.That(dsnGroups[0], Does.Contain(StoreHuawei).And.Contain(AdsHuawei));
    }

    [Test]
    public void DsnFile_IsGitIgnored()
    {
        var gitignore = File.ReadAllText(Path.Combine(RepoRoot(), ".gitignore"));
        Assert.That(gitignore, Does.Contain("huawei/**/sentry-dsn.txt"));
    }

    private static IEnumerable<string> AllProjectFiles() =>
        Directory.EnumerateFiles(SrcRoot(), "*.csproj", SearchOption.AllDirectories)
            .Where(path => !path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}") && !path.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"));

    private static string SrcRoot() => Path.Combine(RepoRoot(), "src");

    private static string RepoRoot() => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(ThisFile())!, "..", "..", ".."));

    private static string ThisFile([CallerFilePath] string path = "") => path;
}
