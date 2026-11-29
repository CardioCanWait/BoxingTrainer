using System.Text.RegularExpressions;
using System.Xml.Linq;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Architecture;

/// <summary>Verifies that the iOS app manifest names the MAUI scene delegate registered by the app head.</summary>
[TestFixture]
public sealed class IosSceneLifecycleConfigurationTests
{
    [Test]
    public void IosManifest_DeclaresSingleWindowMauiSceneAndRegisteredDelegate()
    {
        var manifestPath = Path.Combine(
            RepositoryRoot,
            "src",
            "Ccw.Sports.BoxingTrainer.Maui",
            "Platforms",
            "iOS",
            "Info.plist");
        var document = XDocument.Load(manifestPath);
        var root = document.Root?.Element("dict")
            ?? throw new InvalidOperationException("The iOS Info.plist has no root dictionary.");
        var rootEntries = ReadDictionary(root);
        Assert.That(root.Elements("key").Count(key => key.Value == "UIApplicationSceneManifest"), Is.EqualTo(1));
        Assert.That(rootEntries.ContainsKey("UIApplicationSceneManifest"), Is.True);

        foreach (var environment in new[] { "Dev", "Prod" })
        {
            var partialManifestPath = Path.Combine(
                RepositoryRoot,
                "src",
                "Ccw.Sports.BoxingTrainer.Maui",
                "Platforms",
                "iOS",
                "Environments",
                environment,
                "Configuration.plist");
            var partialManifest = XDocument.Load(partialManifestPath);
            var partialRoot = partialManifest.Root?.Element("dict")
                ?? throw new InvalidOperationException($"The {environment} iOS partial manifest has no root dictionary.");
            Assert.That(ReadDictionary(partialRoot).ContainsKey("UIApplicationSceneManifest"), Is.False);
        }

        var sceneManifest = rootEntries["UIApplicationSceneManifest"];
        Assert.That(sceneManifest.Name.LocalName, Is.EqualTo("dict"));
        var sceneManifestEntries = ReadDictionary(sceneManifest);
        Assert.That(sceneManifestEntries["UIApplicationSupportsMultipleScenes"].Name.LocalName, Is.EqualTo("false"));

        var configurations = ReadDictionary(sceneManifestEntries["UISceneConfigurations"]);
        var applicationConfigurations = configurations["UIWindowSceneSessionRoleApplication"];
        Assert.That(applicationConfigurations.Name.LocalName, Is.EqualTo("array"));
        var configuration = applicationConfigurations.Elements("dict").Single();
        var configurationEntries = ReadDictionary(configuration);

        Assert.That(configurationEntries["UISceneConfigurationName"].Value, Is.EqualTo("__MAUI_DEFAULT_SCENE_CONFIGURATION__"));
        Assert.That(configurationEntries["UISceneDelegateClassName"].Value, Is.EqualTo("SceneDelegate"));

        var delegatePath = Path.Combine(
            RepositoryRoot,
            "src",
            "Ccw.Sports.BoxingTrainer.Maui",
            "Platforms",
            "iOS",
            "SceneDelegate.cs");
        Assert.That(File.Exists(delegatePath), Is.True);
        var delegateSource = File.ReadAllText(delegatePath);
        Assert.That(
            Regex.IsMatch(
                delegateSource,
                @"(?m)^\s*\[Register\(""SceneDelegate""\)\]\s*public\s+(?:(?:sealed|abstract|partial)\s+)*class\s+SceneDelegate\s*:\s*MauiUISceneDelegate\b",
                RegexOptions.CultureInvariant | RegexOptions.NonBacktracking),
            Is.True);
    }

    private static IReadOnlyDictionary<string, XElement> ReadDictionary(XElement dictionary)
    {
        var elements = dictionary.Elements().ToArray();
        Assert.That(elements.Length % 2, Is.Zero);

        var entries = new Dictionary<string, XElement>(StringComparer.Ordinal);
        for (var index = 0; index < elements.Length; index += 2)
        {
            Assert.That(elements[index].Name.LocalName, Is.EqualTo("key"));
            entries.Add(elements[index].Value, elements[index + 1]);
        }

        return entries;
    }

    private static string RepositoryRoot => Path.GetFullPath(Path.Combine(
        TestContext.CurrentContext.TestDirectory,
        "..",
        "..",
        "..",
        "..",
        ".."));
}
