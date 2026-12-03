using Ccw.Sports.BoxingTrainer.Domain.Audio;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Audio;

/// <summary>The recording key of every coach line.</summary>
[TestFixture]
public sealed class PureCoachLinesTests
{
    [TestCase(CoachLine.ThirtySecondsLeft, "transition.thirty-seconds-left")]
    [TestCase(CoachLine.ThirtySecondsStart, "transition.thirty-seconds-start")]
    [TestCase(CoachLine.TwentySecondsLeft, "transition.twenty-seconds-left")]
    [TestCase(CoachLine.TenSecondsLeft, "transition.ten-seconds-left")]
    [TestCase(CoachLine.Rest, "transition.rest-start")]
    [TestCase(CoachLine.LastRound, "transition.last-round")]
    [TestCase(CoachLine.Breathe, "instruction.breathe")]
    public void Key_NamesTheLineWhateverItsWording(CoachLine line, string key) =>
        Assert.That(PureCoachLines.Key(line).Value, Is.EqualTo(key));

    [Test]
    public void EveryLine_HasItsOwnKeyInTheVocabulary()
    {
        var keys = Enum.GetValues<CoachLine>().Select(PureCoachLines.Key).ToList();

        Assert.Multiple(() =>
        {
            Assert.That(keys, Is.Unique);
            Assert.That(PureAudioVocabulary.FixedKeys(), Is.SupersetOf(keys));
            Assert.That(PureCoachLines.NewKeys(), Has.Count.EqualTo(8));
        });
    }
}
