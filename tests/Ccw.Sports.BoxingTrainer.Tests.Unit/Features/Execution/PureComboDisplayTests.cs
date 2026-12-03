using Ccw.Sports.BoxingTrainer.Primitives.Features.Execution;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Execution;

/// <summary>How the combination on the workout screen is highlighted move by move and sized by its length.</summary>
[TestFixture]
public sealed class PureComboDisplayTests
{
    private static readonly string[] Moves = ["Jab", "Cross", "Lead hook"];

    [Test]
    public void ComboParts_MarkSpokenCurrentAndUpcoming()
    {
        var parts = PureComboDisplay.Parts(Moves, 1);

        Assert.That(parts, Is.EqualTo(new[]
        {
            new ComboPart("Jab", ComboPartState.Spoken),
            new ComboPart("Cross", ComboPartState.Current),
            new ComboPart("Lead hook", ComboPartState.Upcoming),
        }));
    }

    [TestCase(-1)]
    [TestCase(3)]
    public void ComboParts_WithNoMoveBeingSpoken_AreAllIdle(int spokenMove) =>
        Assert.That(PureComboDisplay.Parts(Moves, spokenMove).Select(p => p.State), Has.All.EqualTo(ComboPartState.Idle));

    [TestCase(0, 3)]
    [TestCase(2, 2)]
    [TestCase(3, 3)]
    [TestCase(7, 3)]
    public void ComboMoves_AreTheOnesTheCoachCalls(int called, int shown) =>
        Assert.That(PureComboDisplay.Called(Moves, called), Is.EqualTo(Moves.Take(shown)));

    [Test]
    public void ComboParts_OfNothing_AreNone() => Assert.That(PureComboDisplay.Parts([], 0), Is.Empty);

    [TestCase(1, ComboTextSize.Large)]
    [TestCase(32, ComboTextSize.Large)]
    [TestCase(33, ComboTextSize.Medium)]
    [TestCase(48, ComboTextSize.Medium)]
    [TestCase(49, ComboTextSize.Small)]
    public void ComboFontSize_StepsDownWithLength(int characters, ComboTextSize expected) =>
        Assert.That(PureComboDisplay.SizeOf([new string('a', characters)]), Is.EqualTo(expected));

    [TestCase(20, ComboTextSize.Large)]
    [TestCase(21, ComboTextSize.Medium)]
    [TestCase(48, ComboTextSize.Medium)]
    [TestCase(49, ComboTextSize.Small)]
    public void ComboFontSize_BesideTheBlockButton_StepsDownSooner(int characters, ComboTextSize expected) =>
        Assert.That(PureComboDisplay.SizeOf([new string('a', characters)], besideBlockButton: true), Is.EqualTo(expected));

    [Test]
    public void ComboFontSize_CountsTheSeparatorsBetweenMoves() =>
        // 12 + 12 + 12 letters and two separators of three characters.
        Assert.That(PureComboDisplay.SizeOf([new string('a', 12), new string('b', 12), new string('c', 12)]), Is.EqualTo(ComboTextSize.Medium));
}
