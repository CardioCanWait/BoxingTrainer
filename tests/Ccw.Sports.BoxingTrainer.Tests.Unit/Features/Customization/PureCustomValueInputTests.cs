using Ccw.Sports.BoxingTrainer.Primitives.Features.Customization;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Customization;

/// <summary>Parsing of the values typed into the customize screen's tap-to-edit dialog.</summary>
[TestFixture]
public sealed class PureCustomValueInputTests
{
    [TestCase("2:30", 150)]
    [TestCase(" 0:45 ", 45)]
    [TestCase("10:00", 600)]
    [TestCase("150", 150)]
    [TestCase("0", 0)]
    public void ParseDurationSeconds_ReadsClockAndPlainSeconds(string text, int expected) =>
        Assert.That(PureCustomValueInput.ParseDurationSeconds(text), Is.EqualTo(expected));

    [TestCase(null)]
    [TestCase("")]
    [TestCase("abc")]
    [TestCase("2:75")]
    [TestCase("1:2:3")]
    [TestCase("-5")]
    [TestCase("2.5")]
    [TestCase("123456")]
    [TestCase(":30")]
    public void ParseDurationSeconds_RejectsText_ThatIsNotADuration(string? text) =>
        Assert.That(PureCustomValueInput.ParseDurationSeconds(text), Is.Null);

    [TestCase("7", 7)]
    [TestCase(" 12 ", 12)]
    public void ParseWholeNumber_ReadsDigits(string text, int expected) =>
        Assert.That(PureCustomValueInput.ParseWholeNumber(text), Is.EqualTo(expected));

    [TestCase(null)]
    [TestCase("")]
    [TestCase("3:00")]
    [TestCase("1.5")]
    [TestCase("x")]
    public void ParseWholeNumber_RejectsEverythingElse(string? text) =>
        Assert.That(PureCustomValueInput.ParseWholeNumber(text), Is.Null);
}
