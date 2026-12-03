using Ccw.Sports.BoxingTrainer.Domain.Audio;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Audio;

[TestFixture]
public sealed class PureCoachToneTests
{
    [TestCase(AudioFragmentCategory.Technique, "jab", CoachMoment.RoundCall, VoiceTone.Command)]
    [TestCase(AudioFragmentCategory.Technique, "number-1", CoachMoment.RoundCall, VoiceTone.Command)]
    [TestCase(AudioFragmentCategory.Technique, "jab", CoachMoment.Easy, VoiceTone.Calm)]
    [TestCase(AudioFragmentCategory.Duration, "20-seconds", CoachMoment.RoundCall, VoiceTone.Command)]
    [TestCase(AudioFragmentCategory.Duration, "20-seconds", CoachMoment.RoundTimeCall, VoiceTone.Motivating)]
    [TestCase(AudioFragmentCategory.Duration, "20-seconds", CoachMoment.Easy, VoiceTone.Calm)]
    [TestCase(AudioFragmentCategory.Transition, "thirty-seconds-start-2", CoachMoment.RoundCall, VoiceTone.Command)]
    [TestCase(AudioFragmentCategory.Transition, "thirty-seconds-start-2", CoachMoment.RoundTimeCall, VoiceTone.Motivating)]
    [TestCase(AudioFragmentCategory.Transition, "two-minutes-left", CoachMoment.RoundTimeCall, VoiceTone.Motivating)]
    [TestCase(AudioFragmentCategory.Transition, "ten-seconds-left", CoachMoment.RoundTimeCall, VoiceTone.Motivating)]
    [TestCase(AudioFragmentCategory.Transition, "finisher", CoachMoment.RoundTimeCall, VoiceTone.Motivating)]
    [TestCase(AudioFragmentCategory.Transition, "last-round", CoachMoment.RoundCall, VoiceTone.Motivating)]
    [TestCase(AudioFragmentCategory.Transition, "round-start", CoachMoment.RoundCall, VoiceTone.Command)]
    [TestCase(AudioFragmentCategory.Transition, "round-end", CoachMoment.RoundCall, VoiceTone.Command)]
    [TestCase(AudioFragmentCategory.Transition, "round-end", CoachMoment.Easy, VoiceTone.Calm)]
    [TestCase(AudioFragmentCategory.Transition, "rest-start", CoachMoment.RoundTimeCall, VoiceTone.Calm)]
    [TestCase(AudioFragmentCategory.Instruction, "breathe", CoachMoment.RoundCall, VoiceTone.Calm)]
    [TestCase(AudioFragmentCategory.Instruction, "keep-guard-up", CoachMoment.RoundCall, VoiceTone.Command)]
    [TestCase(AudioFragmentCategory.Feedback, "keep-going", CoachMoment.RoundCall, VoiceTone.Motivating)]
    [TestCase(AudioFragmentCategory.Feedback, "slowing-down", CoachMoment.RoundCall, VoiceTone.Calm)]
    [TestCase(AudioFragmentCategory.Feedback, "speeding-up", CoachMoment.RoundCall, VoiceTone.Calm)]
    public void For_ChoosesTheToneOfTheLineAtTheMoment(AudioFragmentCategory category, string name, CoachMoment moment, VoiceTone expected) =>
        Assert.That(PureCoachTone.For(new AudioFragmentKey(category, name), moment), Is.EqualTo(expected));

    [Test]
    public void For_EverythingOutsideRoundsIsCalm() =>
        Assert.That(PureAudioVocabulary.FixedKeys().Select(k => PureCoachTone.For(k, CoachMoment.Easy)), Is.All.EqualTo(VoiceTone.Calm));
}
