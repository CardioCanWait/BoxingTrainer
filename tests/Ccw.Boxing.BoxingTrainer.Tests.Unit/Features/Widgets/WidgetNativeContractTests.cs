using Ccw.Boxing.BoxingTrainer.Primitives.Features.Widgets;
using NUnit.Framework;

namespace Ccw.Boxing.BoxingTrainer.Tests.Unit.Features.Widgets;

/// <summary>
/// Guards the literals that the C# host and the Swift widget extension must share, without running Xcode: the App Group, the document file names and
/// the WidgetKit kind. The XCTests assert the same literals from the Swift side, so renaming one in a single language fails a test in the other.
/// </summary>
[TestFixture]
public sealed class WidgetNativeContractTests
{
    private static string RepositoryRoot()
    {
        var root = TestContext.CurrentContext.TestDirectory;
        while (!File.Exists(Path.Combine(root, "Ccw.Boxing.BoxingTrainer.sln")))
            root = Directory.GetParent(root)?.FullName ?? throw new DirectoryNotFoundException("Repository root not found.");
        return root;
    }

    private static string Read(params string[] relative) => File.ReadAllText(Path.Combine([RepositoryRoot(), .. relative]));

    [Test]
    public void SwiftRepositoryUsesTheSameAppGroupFileNamesAndKindAsThePrimitives()
    {
        var swift = Read("native", "AppleWidgets", "SampleWidgets", "WidgetSharedRepository.swift");

        Assert.That(swift, Does.Contain($"static let appGroup = \"{WidgetStorage.AppGroup}\""));
        Assert.That(swift, Does.Contain($"static let snapshotFilename = \"{WidgetStorage.SnapshotFileName}\""));
        Assert.That(swift, Does.Contain($"static let settingsFilename = \"{WidgetStorage.SettingsFileName}\""));
        Assert.That(swift, Does.Contain($"static let sampleKind = \"{WidgetKinds.SampleWidget}\""));
    }

    [Test]
    public void SwiftPreviewSampleUsesTheSameFixedMomentAsThePrimitives()
    {
        var seconds = string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0:N0}", PureWidgetPreviewSample.PreviewMomentUnixSeconds).Replace(',', '_');

        Assert.That(Read("native", "AppleWidgets", "SampleWidgets", "SampleWidgetTimelineProvider.swift"), Does.Contain($"static let previewMomentSeconds: Int64 = {seconds}"));
    }

    [TestCase("native/AppleWidgets/SampleWidgets/SampleWidgets.entitlements")]
    [TestCase("src/Ccw.Boxing.BoxingTrainer.Maui/Platforms/iOS/Entitlements.plist")]
    public void BothEntitlementFilesDeclareTheSharedAppGroup(string relativePath) =>
        Assert.That(Read(relativePath.Split('/')), Does.Contain($"<string>{WidgetStorage.AppGroup}</string>"));

    /// <summary>The scheme launches the extension for one widget kind (<c>_XCWidgetKind</c>); a stale kind would run Xcode's widget debugging against nothing.</summary>
    [Test]
    public void SchemeLaunchesTheDeclaredWidgetKind() =>
        Assert.That(Read("native", "AppleWidgets", "AppleWidgets.xcodeproj", "xcshareddata", "xcschemes", "SampleWidgets.xcscheme"),
            Does.Contain($"value = \"{WidgetKinds.SampleWidget}\""));
}
