using System.Xml.Linq;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Architecture;

/// <summary>Verifies that the native toolbar adapter's accessibility labels, the sample widget's strings and the workout audio notification exist in every supported language.</summary>
[TestFixture]
public sealed class AndroidStringsLocalizationFilesTests
{
    /// <summary>
    /// Android looks up Hebrew and Indonesian under their old codes, <c>iw</c> and <c>in</c>. It never finds texts in <c>values-he</c> or
    /// <c>values-id</c> and shows English instead.
    /// </summary>
    private static readonly string[] ExpectedLocalizedDirectories =
    [
        "values-ar",
        "values-b+zh+Hans",
        "values-b+zh+Hant",
        "values-cs",
        "values-da",
        "values-de",
        "values-el",
        "values-es",
        "values-fi",
        "values-fr",
        "values-hi",
        "values-in",
        "values-it",
        "values-iw",
        "values-ja",
        "values-ko",
        "values-ms",
        "values-nb",
        "values-nl",
        "values-pl",
        "values-pt-rBR",
        "values-ro",
        "values-ru",
        "values-sv",
        "values-th",
        "values-tl",
        "values-tr",
        "values-uk",
        "values-vi",
        "values-zh-rCN",
        "values-zh-rTW"
    ];

    /// <summary>The navigation accessibility labels of the toolbar adapter and the strings of the sample widget; every language file carries exactly these.</summary>
    private static readonly string[] ExpectedStringNames =
    [
        "audio_session_channel_name",
        "audio_session_notification_text",
        "audio_session_notification_title",
        "navigation_open_drawer",
        "navigation_up",
        "widget_added_toast",
        "widget_data_time_content_description",
        "widget_provider_label",
        "widget_sample_description",
        "widget_sample_refreshes_label"
    ];

    [Test]
    public void AndroidLocalizedStringsFiles_Exist_ForEveryPlannedLanguage()
    {
        var resourceRoot = GetAndroidResourcesRoot();
        // API-level qualifiers such as values-v31 hold dimensions, not translations, so only language folders are compared.
        var existingDirectories = Directory
            .GetDirectories(resourceRoot, "values-*", SearchOption.TopDirectoryOnly)
            .Select(Path.GetFileName)
            .Where(static name => !IsApiLevelQualifier(name!))
            .OrderBy(static name => name, StringComparer.Ordinal)
            .ToArray();

        Assert.That(existingDirectories, Is.EqualTo(ExpectedLocalizedDirectories));
    }

    [Test]
    public void AndroidLocalizedStringsFiles_ContainOnlyTheExpectedKeys()
    {
        foreach (var directoryName in ExpectedLocalizedDirectories)
        {
            var stringsFilePath = Path.Combine(GetAndroidResourcesRoot(), directoryName, "strings.xml");

            Assert.That(File.Exists(stringsFilePath), Is.True, $"Missing localized strings file: {stringsFilePath}");

            var document = XDocument.Load(stringsFilePath);
            var stringNames = document.Root?
                .Elements("string")
                .Select(static element => element.Attribute("name")?.Value)
                .OrderBy(static name => name, StringComparer.Ordinal)
                .ToArray();

            Assert.That(stringNames, Is.EqualTo(ExpectedStringNames), $"Unexpected string keys in {stringsFilePath}");
        }
    }

    [TestCase("values-zh-rCN", "values-b+zh+Hans")]
    [TestCase("values-zh-rTW", "values-b+zh+Hant")]
    public void ChineseScriptResources_PreserveExistingRegionalTranslations(string regionalDirectory, string scriptDirectory)
    {
        var resourceRoot = GetAndroidResourcesRoot();
        Assert.That(
            File.ReadAllBytes(Path.Combine(resourceRoot, scriptDirectory, "strings.xml")),
            Is.EqualTo(File.ReadAllBytes(Path.Combine(resourceRoot, regionalDirectory, "strings.xml"))));
    }

    /// <summary>True for an Android API-level resource folder such as <c>values-v31</c>.</summary>
    private static bool IsApiLevelQualifier(string directoryName) =>
        directoryName.StartsWith("values-v", StringComparison.Ordinal)
        && directoryName.Length > "values-v".Length
        && directoryName["values-v".Length..].All(char.IsAsciiDigit);

    private static string GetAndroidResourcesRoot()
    {
        return Path.GetFullPath(Path.Combine(
            TestContext.CurrentContext.TestDirectory,
            "..",
            "..",
            "..",
            "..",
            "..",
            "src",
            "Ccw.Sports.BoxingTrainer.Maui.Android",
            "Resources"));
    }
}
