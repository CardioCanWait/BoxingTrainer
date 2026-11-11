using Ccw.Boxing.BoxingTrainer.Primitives.Features.Widgets;
using NUnit.Framework;

namespace Ccw.Boxing.BoxingTrainer.Tests.Unit.Features.Widgets;

/// <summary>Pins that every widget kind has exactly one valid, unique preview image name that Android resource naming accepts.</summary>
[TestFixture]
public sealed class PureWidgetPreviewCatalogTests
{
    [Test]
    public void TheStarterDeclaresExactlyOneWidgetKind() =>
        Assert.That(WidgetKinds.All, Is.EqualTo(new[] { WidgetKinds.SampleWidget }));

    [Test]
    public void EveryWidgetKindHasAUniqueAndroidSafeImageName()
    {
        var names = WidgetKinds.All.Select(PureWidgetPreviewCatalog.ImageName).ToList();

        Assert.That(names, Is.Unique);
        Assert.That(names, Has.All.Matches(@"^[a-z][a-z0-9_]*$"), "Android drawable names allow only lowercase letters, digits and underscores.");
    }

    [Test]
    public void ImageName_ThrowsForAnUnknownKind() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => PureWidgetPreviewCatalog.ImageName("NoSuchWidget"));

    [Test]
    public void EveryKindHasACommittedAndroidPreviewImage()
    {
        var root = TestContext.CurrentContext.TestDirectory;
        while (!File.Exists(Path.Combine(root, "Ccw.Boxing.BoxingTrainer.sln")))
            root = Directory.GetParent(root)?.FullName ?? throw new DirectoryNotFoundException("Repository root not found.");
        var folder = Path.Combine(root, "src", "Ccw.Boxing.BoxingTrainer.Maui.Android", "Resources", "drawable-nodpi");

        foreach (var kind in WidgetKinds.All)
            Assert.That(File.Exists(Path.Combine(folder, PureWidgetPreviewCatalog.ImageName(kind) + ".png")), Is.True, $"{kind}: preview image is missing. Run scripts/regenerate-widget-previews.sh.");
    }
}
