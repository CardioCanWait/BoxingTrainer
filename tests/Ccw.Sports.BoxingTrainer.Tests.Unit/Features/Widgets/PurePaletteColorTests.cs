using Ccw.Sports.BoxingTrainer.Primitives.Features.Widgets;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Widgets;

/// <summary>Pins the colour maths of the widgets page's palette: hue runs left to right, brightness falls from top to bottom, saturation is full, and a colour maps back to the position that produced it.</summary>
[TestFixture]
public sealed class PurePaletteColorTests
{
    [TestCase(0.0, 0.0, "#FF0000")]
    [TestCase(1.0 / 6, 0.0, "#FFFF00")]
    [TestCase(2.0 / 6, 0.0, "#00FF00")]
    [TestCase(0.5, 0.0, "#00FFFF")]
    [TestCase(4.0 / 6, 0.0, "#0000FF")]
    [TestCase(5.0 / 6, 0.0, "#FF00FF")]
    [TestCase(1.0, 0.0, "#FF0000")]
    [TestCase(0.0, 0.5, "#800000")]
    [TestCase(0.0, 1.0, "#000000")]
    [TestCase(0.5, 1.0, "#000000")]
    public void FromPosition_ReturnsTheHueAndBrightnessAtThatPoint(double x, double y, string expected) =>
        Assert.That(PurePaletteColor.FromPosition(x, y), Is.EqualTo(expected));

    [Test]
    public void FromPosition_ClampsPositionsOutsideThePalette()
    {
        Assert.That(PurePaletteColor.FromPosition(-3, -3), Is.EqualTo("#FF0000"));
        Assert.That(PurePaletteColor.FromPosition(0.5, 9), Is.EqualTo("#000000"));
        Assert.That(PurePaletteColor.FromPosition(double.NaN, double.NaN), Is.EqualTo("#FF0000"));
    }

    [TestCase(0.0, 0.0)]
    [TestCase(0.1, 0.2)]
    [TestCase(0.33, 0.5)]
    [TestCase(0.5, 0.0)]
    [TestCase(0.77, 0.1)]
    [TestCase(0.9, 0.3)]
    public void ToPosition_MapsAColourBackToItsPalettePosition(double x, double y)
    {
        var (backX, backY) = PurePaletteColor.ToPosition(PurePaletteColor.FromPosition(x, y));

        Assert.That(backX, Is.EqualTo(x).Within(0.01));
        Assert.That(backY, Is.EqualTo(y).Within(0.01));
    }

    [Test]
    public void ToPosition_PlacesGreysAtTheLeftAtTheirBrightness()
    {
        var (x, y) = PurePaletteColor.ToPosition("#808080");

        Assert.That(x, Is.EqualTo(0));
        Assert.That(y, Is.EqualTo(0.5).Within(0.01));
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("nonsense")]
    public void ToPosition_FallsBackToTheDefaultBackgroundForAnInvalidColour(string? hex) =>
        Assert.That(PurePaletteColor.ToPosition(hex), Is.EqualTo(PurePaletteColor.ToPosition("#1E1E1E")));
}
