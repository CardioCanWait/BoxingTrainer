using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Xml.Linq;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Widgets;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Widgets;

/// <summary>
/// Keeps the committed widget preview images from going stale. <c>tests/Fixtures/Widgets/preview-fingerprints.json</c> lists, per widget, the source files
/// that define how it looks (layouts, drawing classes, the sample data) and a hash of them taken when its preview image was last regenerated; these tests
/// recompute the hash, so changing a widget's look without regenerating the image fails here. The hash is computed exactly like
/// <c>scripts/widget-previews.py</c> does (the failure messages name the script to run). The manifest must also cover every widget kind the app declares,
/// so a new widget cannot ship without a preview.
/// </summary>
[TestFixture]
public sealed class WidgetPreviewFingerprintTests
{
    private sealed record Manifest(List<Widget> Widgets);

    private sealed record Widget(string Kind, string Image, List<string> Sources, string SourceHash, Strings? Strings, Preview? Ios);

    /// <summary>The English resource keys of one resource file whose text is drawn into a preview image.</summary>
    private sealed record Strings(string File, List<string> Keys);

    /// <summary>The preview of one platform's widget: its committed image, the sources that define its look, the strings drawn into it and the hash of all of them taken when the image was generated.</summary>
    private sealed record Preview(string Image, List<string> Sources, string SourceHash, Strings? Strings);

    /// <summary>One preview to check, named for the failure message: <c>SampleWidget (android)</c>.</summary>
    private sealed record Entry(string Name, string Kind, Preview Preview);

    private static string RepositoryRoot()
    {
        var root = TestContext.CurrentContext.TestDirectory;
        while (!File.Exists(Path.Combine(root, "Ccw.Sports.BoxingTrainer.sln")))
            root = Directory.GetParent(root)?.FullName ?? throw new DirectoryNotFoundException("Repository root not found.");
        return root;
    }

    /// <summary>Every preview of the manifest: the Android widget of each kind and, where it has one, its Apple counterpart.</summary>
    private static List<Entry> LoadEntries()
    {
        var path = Path.Combine(RepositoryRoot(), "tests", "Fixtures", "Widgets", "preview-fingerprints.json");
        var manifest = JsonSerializer.Deserialize<Manifest>(File.ReadAllText(path), new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;
        var entries = new List<Entry>();
        foreach (var widget in manifest.Widgets)
        {
            entries.Add(new Entry($"{widget.Kind} (android)", widget.Kind, new Preview(widget.Image, widget.Sources, widget.SourceHash, widget.Strings)));
            if (widget.Ios is not null)
                entries.Add(new Entry($"{widget.Kind} (ios)", widget.Kind, widget.Ios));
        }

        return entries;
    }

    /// <summary>The English value of a key of an Android strings.xml or an Apple Localizable.xcstrings.</summary>
    private static string EnglishValue(string root, Strings strings, string key)
    {
        var path = Path.Combine(root, strings.File);
        if (path.EndsWith(".xcstrings", StringComparison.Ordinal))
        {
            using var document = JsonDocument.Parse(File.ReadAllText(path));
            return document.RootElement.GetProperty("strings").GetProperty(key).GetProperty("localizations").GetProperty("en").GetProperty("stringUnit").GetProperty("value").GetString()!;
        }

        return XDocument.Load(path).Descendants("string").First(e => (string?)e.Attribute("name") == key).Value;
    }

    /// <summary>
    /// SHA-256 over each source's repository-relative path, a line feed, its content with CRLF turned into LF, and a line feed; then, for each listed string, its file, key and
    /// English value, each followed by a line feed. The same as the script, so only the strings drawn into the image count and rewording one forces a regeneration.
    /// </summary>
    private static string HashOf(string root, IEnumerable<string> sources, Strings? strings = null)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        foreach (var source in sources)
        {
            hash.AppendData(Encoding.UTF8.GetBytes(source + "\n"));
            var text = Encoding.UTF8.GetString(File.ReadAllBytes(Path.Combine(root, source))).Replace("\r\n", "\n", StringComparison.Ordinal);
            hash.AppendData(Encoding.UTF8.GetBytes(text + "\n"));
        }

        if (strings is not null)
        {
            foreach (var key in strings.Keys)
                hash.AppendData(Encoding.UTF8.GetBytes($"{strings.File}\n{key}\n{EnglishValue(root, strings, key)}\n"));
        }

        return Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant();
    }

    [TestCase("(android)")]
    [TestCase("(ios)")]
    public void EveryWidgetKindHasExactlyOnePreviewEntryPerPlatform(string platform)
    {
        var covered = LoadEntries().Where(e => e.Name.EndsWith(platform, StringComparison.Ordinal)).Select(e => e.Kind).ToList();

        Assert.That(WidgetKinds.All.Except(covered), Is.Empty, $"A widget kind has no {platform} preview entry; add it to tests/Fixtures/Widgets/preview-fingerprints.json and give it a preview image.");
        Assert.That(covered, Is.EqualTo(WidgetKinds.All), $"The starter ships exactly one widget per platform; the {platform} manifest lists a kind the app does not declare.");
    }

    [Test]
    public void EveryEntryNamesAnExistingImageAndExistingSources()
    {
        var root = RepositoryRoot();
        foreach (var entry in LoadEntries())
        {
            Assert.That(File.Exists(Path.Combine(root, entry.Preview.Image)), Is.True, $"{entry.Name}: preview image {entry.Preview.Image} is missing. Run the matching regenerate script in scripts/.");
            Assert.That(entry.Preview.Sources, Is.Not.Empty, $"{entry.Name} lists no sources.");
            foreach (var source in entry.Preview.Sources)
                Assert.That(File.Exists(Path.Combine(root, source)), Is.True, $"{entry.Name}: source {source} no longer exists; update preview-fingerprints.json.");
        }
    }

    [Test]
    public void PreviewImagesMatchTheCurrentWidgetSources()
    {
        var root = RepositoryRoot();
        var stale = LoadEntries().Where(e => HashOf(root, e.Preview.Sources, e.Preview.Strings) != e.Preview.SourceHash).Select(e => e.Name).ToList();

        Assert.That(stale, Is.Empty,
            "The look of these widgets changed since their preview images were generated: " + string.Join(", ", stale)
            + ". Run scripts/regenerate-widget-previews.sh (Android) or scripts/regenerate-apple-widget-previews.sh (iOS) and commit the new images and preview-fingerprints.json.");
    }

    [Test]
    public void EveryTrackedStringKeyExistsInItsResourceFile()
    {
        var root = RepositoryRoot();
        foreach (var entry in LoadEntries().Where(e => e.Preview.Strings is not null))
        {
            foreach (var key in entry.Preview.Strings!.Keys)
                Assert.DoesNotThrow(() => EnglishValue(root, entry.Preview.Strings, key), $"{entry.Name}: string key '{key}' is not in {entry.Preview.Strings.File}; update preview-fingerprints.json.");
        }
    }

    [Test]
    public void RewordingATrackedStringChangesTheHashButAnUnrelatedStringDoesNot()
    {
        var root = Path.Combine(Path.GetTempPath(), "fingerprint-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            File.WriteAllText(Path.Combine(root, "source.txt"), "x");
            var strings = new Strings("strings.xml", ["shown"]);
            void Write(string shown, string other) => File.WriteAllText(Path.Combine(root, "strings.xml"),
                $"<resources><string name=\"shown\">{shown}</string><string name=\"other\">{other}</string></resources>");

            Write("Hello", "Alpha");
            var baseline = HashOf(root, ["source.txt"], strings);
            Write("Hello", "Beta");
            var unrelatedEdited = HashOf(root, ["source.txt"], strings);
            Write("Hello there", "Beta");
            var shownEdited = HashOf(root, ["source.txt"], strings);

            Assert.That(unrelatedEdited, Is.EqualTo(baseline), "editing a string that is not drawn into the image must not force a regeneration");
            Assert.That(shownEdited, Is.Not.EqualTo(baseline), "rewording a string that is drawn into the image must fail the guard");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }
}
