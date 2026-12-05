using Ccw.Sports.BoxingTrainer.Primitives.Features.Home;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Home;

/// <summary>Covers how <see cref="PureTitleFit"/> sizes the home card title so its words are not broken across lines.</summary>
[TestFixture]
public class PureTitleFitTests
{
    [Test]
    public void Words_SplitAtSpacesAndAfterHyphens() =>
        Assert.That(PureTitleFit.Words("High-Intensity  Intervals"), Is.EqualTo(new[] { "High-", "Intensity", "Intervals" }));

    [Test]
    public void FontSize_KeepsTheLargestSize_WhenTheWidestWordFits() =>
        Assert.That(PureTitleFit.FontSize(52, 28, 250, 288), Is.EqualTo(52));

    [Test]
    public void FontSize_ShrinksSoTheWidestWordFits() =>
        Assert.That(PureTitleFit.FontSize(52, 28, 377, 288), Is.EqualTo(39));

    [Test]
    public void FontSize_NeverGoesBelowTheSmallestSize() =>
        Assert.That(PureTitleFit.FontSize(52, 28, 900, 288), Is.EqualTo(28));

    [TestCase(0, 288)]
    [TestCase(250, 0)]
    [TestCase(250, -1)]
    public void FontSize_KeepsTheLargestSize_WhenNothingIsMeasuredYet(double widestWord, double available) =>
        Assert.That(PureTitleFit.FontSize(52, 28, widestWord, available), Is.EqualTo(52));
}
