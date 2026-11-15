using System.Xml.Linq;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Widgets;

/// <summary>
/// Guards the Android sample widget's resources without running Android: the layout may only use views a RemoteViews can inflate, carries no
/// refresh control, declares every view id the provider looks up by name, and the widget info file points at layout and strings that exist.
/// </summary>
[TestFixture]
public sealed class AndroidWidgetLayoutTests
{
    private static readonly XNamespace Android = "http://schemas.android.com/apk/res/android";

    /// <summary>The view ids <c>SampleWidgetProvider</c> resolves by name at runtime; a rename in only one place would break the widget silently.</summary>
    private static readonly string[] ProviderViewIds =
    [
        "sample_widget_root", "sample_widget_title", "sample_widget_value", "sample_widget_label", "sample_widget_timestamp",
    ];

    private static string AndroidResources()
    {
        var root = TestContext.CurrentContext.TestDirectory;
        while (!File.Exists(Path.Combine(root, "Ccw.Sports.BoxingTrainer.sln")))
            root = Directory.GetParent(root)?.FullName ?? throw new DirectoryNotFoundException("Repository root not found.");

        return Path.Combine(root, "src", "Ccw.Sports.BoxingTrainer.Maui.Android", "Resources");
    }

    private static IEnumerable<string> WidgetLayouts() =>
        Directory.GetFiles(Path.Combine(AndroidResources(), "layout"), "*widget*.axml");

    [Test]
    public void TheStarterShipsAtLeastOneWidgetLayout() => Assert.That(WidgetLayouts(), Is.Not.Empty);

    [Test]
    public void WidgetLayoutsUseRemoteViewsSupportedElements()
    {
        string[] supported = ["FrameLayout", "LinearLayout", "RelativeLayout", "GridLayout", "AbsoluteLayout", "AnalogClock", "Button", "Chronometer", "ImageButton", "ImageView", "ProgressBar", "TextClock", "TextView", "AdapterViewFlipper", "GridView", "ListView", "StackView", "ViewFlipper", "include", "merge"];
        foreach (var path in WidgetLayouts())
        {
            var unsupported = XDocument.Load(path).Root!.DescendantsAndSelf()
                .Where(element => !supported.Contains(element.Name.LocalName));
            Assert.That(unsupported, Is.Empty, $"{Path.GetFileName(path)} contains an element that RemoteViews cannot inflate.");
        }
    }

    /// <summary>A widget redraws on its schedule and when the app asks; tapping it opens the app, so no layout carries a refresh button or spinner.</summary>
    [Test]
    public void NoWidgetLayoutHasARefreshControl()
    {
        foreach (var path in WidgetLayouts())
        {
            var refreshIds = XDocument.Load(path).Descendants()
                .Select(element => (string?)element.Attribute(Android + "id"))
                .Where(id => id is not null && id.Contains("refresh", StringComparison.OrdinalIgnoreCase));
            Assert.That(refreshIds, Is.Empty, $"{Path.GetFileName(path)} must not contain a refresh control.");
        }
    }

    [Test]
    public void SampleLayoutDeclaresEveryViewTheProviderLooksUp()
    {
        var ids = XDocument.Load(Path.Combine(AndroidResources(), "layout", "sample_widget.axml")).Descendants()
            .Select(element => (string?)element.Attribute(Android + "id"))
            .Where(id => id is not null)
            .Select(id => id!.Replace("@+id/", string.Empty).Replace("@id/", string.Empty))
            .ToHashSet();

        Assert.That(ids, Is.SupersetOf(ProviderViewIds));
    }

    [Test]
    public void WidgetInfoPointsAtExistingLayoutAndStrings()
    {
        var info = XDocument.Load(Path.Combine(AndroidResources(), "xml", "sample_widget_info.xml")).Root!;
        var strings = XDocument.Load(Path.Combine(AndroidResources(), "values", "strings.xml")).Root!
            .Elements("string").Select(element => (string?)element.Attribute("name")).ToHashSet();

        var layout = ((string?)info.Attribute(Android + "initialLayout"))!.Replace("@layout/", string.Empty);
        Assert.That(File.Exists(Path.Combine(AndroidResources(), "layout", layout + ".axml")), Is.True, "initialLayout must exist.");
        foreach (var attribute in new[] { "label", "description" })
        {
            var key = ((string?)info.Attribute(Android + attribute))!.Replace("@string/", string.Empty);
            Assert.That(strings, Does.Contain(key), $"{attribute} must reference a string in values/strings.xml.");
        }
    }
}
