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

    [TestCase("有酸素コンディショニング")]
    [TestCase("综合体能")]
    [TestCase("ความฟิตแบบแอโรบิก")]
    public void Words_AreNone_ForScriptsThatWrapWithoutSpaces(string title) =>
        Assert.That(PureTitleFit.Words(title), Is.Empty);

    [Test]
    public void Words_KeepTheSpacedWordsOfAMixedTitle() =>
        Assert.That(PureTitleFit.Words("HIITトレーニング"), Is.EqualTo(new[] { "HIIT" }));

    [Test]
    public void Words_KeepKoreanWords_WhichAreSeparatedBySpaces() =>
        Assert.That(PureTitleFit.Words("복합 컨디셔닝"), Is.EqualTo(new[] { "복합", "컨디셔닝" }));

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
