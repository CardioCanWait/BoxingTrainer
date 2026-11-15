using Ccw.Sports.BoxingTrainer.Maui;
using Ccw.Sports.BoxingTrainer.Maui.Features.Widgets.ViewModels;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Widgets;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Widgets;

/// <summary>Pins that the widgets page shows exactly the widgets the app declares, each with a localized friendly name, a description and the preview image the catalog names.</summary>
[TestFixture]
public sealed class WidgetPreviewCardTests
{
    [Test]
    public void ThereIsOneCardPerDeclaredWidgetKindInTheSameOrder() =>
        Assert.That(WidgetPreviewCard.All.Select(card => card.WidgetKind), Is.EqualTo(WidgetKinds.All));

    [Test]
    public void EveryCardHasANameADescriptionAndTheCatalogImage()
    {
        foreach (var card in WidgetPreviewCard.All)
        {
            Assert.That(card.Name, Is.Not.Empty, card.WidgetKind);
            Assert.That(card.Description, Is.Not.Empty, card.WidgetKind);
            Assert.That(card.Image, Is.EqualTo(PureWidgetPreviewCatalog.ImageName(card.WidgetKind)));
        }
    }

    [Test]
    public void TheSampleCardUsesTheLocalizedSampleTexts()
    {
        var card = WidgetPreviewCard.All.Single(c => c.WidgetKind == WidgetKinds.SampleWidget);

        Assert.That(card.Name, Is.EqualTo(AppResources.WidgetSampleName));
        Assert.That(card.Description, Is.EqualTo(AppResources.WidgetSampleDescription));
    }
}
