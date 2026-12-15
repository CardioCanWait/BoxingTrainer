using System.Text.RegularExpressions;
using System.Xml.Linq;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Architecture;

/// <summary>
/// Checks the usage-telemetry declarations of the MAUI head at source level, next to the shared <c>CCW628</c> rule that demands a declaration on every interactive control:
/// action IDs are stable semantic identifiers (never localized text), exclusions carry a real reason, scroll-depth surfaces drive their visit and readiness from the page, and the
/// iOS host leaves screen reporting to Foundation's Shell tracker so screens are logical routes rather than native view-controller names.
/// </summary>
[TestFixture]
public sealed partial class UsageTelemetryDeclarationTests
{
    private const string UsageNamespace = "clr-namespace:Ccw.Foundation.Maui.Telemetry;assembly=Ccw.Foundation.Maui.Telemetry";
    private const int MaximumActionIdLength = 80;
    private const int MinimumExclusionReasonLength = 20;

    [GeneratedRegex("^[a-z][a-z0-9_]*(\\.[a-z0-9_]+)+$", RegexOptions.None, 1000)]
    private static partial Regex ActionIdShape();

    [Test]
    public void ActionIds_AreStableSemanticIdentifiers()
    {
        var ids = Declarations("ActionId").ToArray();

        Assert.That(ids, Is.Not.Empty, "The app declares action IDs.");
        var invalid = ids
            .Where(declaration => declaration.Value.Length > MaximumActionIdLength || !ActionIdShape().IsMatch(declaration.Value))
            .Select(declaration => $"{declaration.File}: '{declaration.Value}'")
            .ToArray();
        Assert.That(invalid, Is.Empty, "Action IDs are lower_snake segments joined by dots (screen.action), at most 80 characters, never localized or user text:\n" + string.Join('\n', invalid));
    }

    [Test]
    public void ActionIds_BindingExpressionsAreNotUsed()
    {
        var dynamic = Declarations("ActionId").Where(declaration => declaration.Value.Contains('{')).Select(declaration => declaration.File).ToArray();

        Assert.That(dynamic, Is.Empty, "An action ID is a constant, so it can never carry user or workout content.");
    }

    [Test]
    public void ActionIds_StartWithTheirScreenOrViewName()
    {
        var offences = Declarations("ActionId")
            .Where(declaration => !declaration.Value.StartsWith(ScreenPrefix(declaration.File), StringComparison.Ordinal))
            .Select(declaration => $"{declaration.File}: '{declaration.Value}' should start with '{ScreenPrefix(declaration.File)}'")
            .ToArray();

        Assert.That(offences, Is.Empty, string.Join('\n', offences));
    }

    [Test]
    public void Exclusions_NameASpecificReason()
    {
        var exclusions = Declarations("Exclusion").ToArray();

        Assert.That(exclusions, Is.Not.Empty, "Controls without activation events are excluded explicitly.");
        var weak = exclusions
            .Where(declaration => declaration.Value.Length < MinimumExclusionReasonLength || declaration.Value.Contains('{'))
            .Select(declaration => $"{declaration.File}: '{declaration.Value}'")
            .ToArray();
        Assert.That(weak, Is.Empty, "An exclusion states why the control emits no activation event:\n" + string.Join('\n', weak));
    }

    [Test]
    public void ShellTabs_AreExcludedBecauseShellScreenTrackingReportsThem()
    {
        var shell = XDocument.Load(Path.Combine(MauiRoot(), "AppShell.xaml"));
        var contents = shell.Descendants().Where(element => element.Name.LocalName == "ShellContent").ToArray();

        Assert.That(contents, Is.Not.Empty);
        Assert.That(
            contents.Select(content => content.Attributes().FirstOrDefault(attribute => attribute.Name.LocalName == "UsageTelemetry.Exclusion")?.Value),
            Has.All.Contains("Shell screen tracking"));
    }

    [Test]
    public void ShellTabs_HaveDistinctLogicalRoutes()
    {
        var shell = XDocument.Load(Path.Combine(MauiRoot(), "AppShell.xaml"));
        var routes = shell.Descendants()
            .Where(element => element.Name.LocalName == "ShellContent")
            .Select(content => content.Attributes().First(attribute => attribute.Name.LocalName == "Route").Value)
            .ToArray();

        Assert.That(routes, Is.Unique.And.All.Not.Empty, "Shell screen tracking reports the route, so every tab needs its own logical route name.");
    }

    [Test]
    public void ScrollDepthSurfaces_DriveTheirVisitAndReadinessFromThePage()
    {
        var pages = Directory.GetFiles(MauiRoot(), "*.xaml", SearchOption.AllDirectories)
            .Where(file => ElementsNamed(file, "ScrollDepthBehavior").Any())
            .ToArray();

        Assert.That(pages, Is.Not.Empty, "At least one reading surface reports scroll depth.");
        foreach (var page in pages)
        {
            foreach (var behavior in ElementsNamed(page, "ScrollDepthBehavior"))
            {
                var name = behavior.Attributes().Single(attribute => attribute.Name.LocalName == "Name").Value;
                var code = File.ReadAllText(page + ".cs");
                Assert.Multiple(() =>
                {
                    Assert.That(code, Does.Contain(name + ".BeginVisit()"), $"{page} begins a visit when it appears.");
                    Assert.That(code.IndexOf(name + ".BeginVisit()", StringComparison.Ordinal), Is.LessThan(code.IndexOf(name + ".IsContentReady =", StringComparison.Ordinal)), $"{page} begins the visit before it marks the content ready.");
                    Assert.That(code, Does.Contain(name + ".EndVisit()"), $"{page} ends the visit when it disappears.");
                    Assert.That(code, Does.Contain(name + ".IsContentReady ="), $"{page} says when its content is ready.");
                });
            }
        }
    }

    [Test]
    public void ScrollDepthSurfaces_AreScrollViews()
    {
        var offences = Directory.GetFiles(MauiRoot(), "*.xaml", SearchOption.AllDirectories)
            .SelectMany(file => ElementsNamed(file, "ScrollDepthBehavior").Select(behavior => (file, parent: behavior.Parent?.Parent?.Name.LocalName)))
            .Where(item => item.parent != "ScrollView")
            .Select(item => item.file)
            .ToArray();

        Assert.That(offences, Is.Empty, "ScrollDepthBehavior attaches to a ScrollView.");
    }

    [Test]
    public void IosHost_LeavesScreenReportingToTheShellTracker()
    {
        var plist = XDocument.Load(Path.Combine(MauiRoot(), "Platforms", "iOS", "Info.plist"));
        var entries = plist.Root!.Element("dict")!.Elements().ToArray();
        var index = Array.FindIndex(entries, entry => entry.Name == "key" && entry.Value == "FirebaseAutomaticScreenReportingEnabled");

        Assert.That(index, Is.GreaterThanOrEqualTo(0), "Automatic screen reporting is declared.");
        Assert.That(entries[index + 1].Name.LocalName, Is.EqualTo("false"), "Native view-controller names would replace the logical Shell routes.");
    }

    /// <summary>The IDs of a page start with its snake_case name (<c>home_page.</c>); a reusable view drops its <c>View</c> suffix (<c>start_workout_sheet.</c>).</summary>
    private static string ScreenPrefix(string file)
    {
        var name = Path.GetFileNameWithoutExtension(file);
        if (name == "AppShell")
            return "app_shell.";
        var snake = Regex.Replace(name, "(?<!^)([A-Z])", "_$1", RegexOptions.None, TimeSpan.FromSeconds(1)).ToLowerInvariant();
        return (snake.EndsWith("_view", StringComparison.Ordinal) ? snake[..^"_view".Length] : snake) + ".";
    }

    private static IEnumerable<(string File, string Value)> Declarations(string property)
    {
        foreach (var file in Directory.GetFiles(MauiRoot(), "*.xaml", SearchOption.AllDirectories))
        {
            foreach (var attribute in XDocument.Load(file).Descendants().SelectMany(element => element.Attributes()))
            {
                if (attribute.Name.Namespace.NamespaceName == UsageNamespace && attribute.Name.LocalName == $"UsageTelemetry.{property}")
                    yield return (Path.GetRelativePath(MauiRoot(), file), attribute.Value);
            }
        }
    }

    private static IEnumerable<XElement> ElementsNamed(string file, string name) =>
        XDocument.Load(file).Descendants().Where(element => element.Name.LocalName == name);

    private static string MauiRoot() =>
        Path.GetFullPath(Path.Combine(TestContext.CurrentContext.TestDirectory, "..", "..", "..", "..", "..", "src", "Ccw.Sports.BoxingTrainer.Maui"));
}
