using Ccw.Sports.BoxingTrainer.Domain.Audio;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Audio;

/// <summary>The coach lines and their wordings.</summary>
[TestFixture]
public sealed class PureCoachLinesTests
{
    [Test]
    public void Variants_RotateWithoutImmediateRepeat()
    {
        foreach (var line in Enum.GetValues<CoachLine>().Where(l => l != CoachLine.Breathe))
        {
            var firsts = Enumerable.Range(0, 7).Select(turn => PureCoachLines.Rotation(line, turn)[0]).ToList();

            Assert.Multiple(() =>
            {
                Assert.That(PureCoachLines.Variants(line), Has.Count.EqualTo(3), line.ToString());
                Assert.That(firsts.Zip(firsts.Skip(1)), Has.None.Matches<(AudioFragmentKey First, AudioFragmentKey Second)>(p => p.First == p.Second), line.ToString());
                Assert.That(PureCoachLines.Rotation(line, 1), Is.EquivalentTo(PureCoachLines.Variants(line)), "every variant is a fallback");
            });
        }
    }

    [TestCase(CoachLine.ThirtySecondsStart, "duration.30-seconds")]
    [TestCase(CoachLine.TwentySecondsLeft, "duration.20-seconds")]
    [TestCase(CoachLine.TenSecondsLeft, "transition.ten-seconds-left")]
    [TestCase(CoachLine.Rest, "transition.rest-start")]
    [TestCase(CoachLine.LastRound, "transition.last-round")]
    [TestCase(CoachLine.Breathe, "instruction.breathe")]
    public void TheFirstWording_IsTheExistingRecording(CoachLine line, string key) =>
        Assert.That(PureCoachLines.Rotation(line, 0)[0].Value, Is.EqualTo(key));

    [Test]
    public void NewKeys_AreTwentySevenDistinctTransitionKeysInTheVocabulary() =>
        Assert.Multiple(() =>
        {
            Assert.That(PureCoachLines.NewKeys().Distinct().Count(), Is.EqualTo(27));
            Assert.That(PureCoachLines.NewKeys().Select(k => k.Category), Has.All.EqualTo(AudioFragmentCategory.Transition));
            Assert.That(PureAudioVocabulary.FixedKeys(), Is.SupersetOf(PureCoachLines.NewKeys()));
        });
}
