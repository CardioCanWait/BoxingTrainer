using Ccw.Sports.BoxingTrainer.Domain.Audio;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Audio;

/// <summary>The tone table.</summary>
[TestFixture]
public sealed class PureCoachToneTests
{
    [TestCase(AudioFragmentCategory.Technique, "jab", VoiceTone.Energetic)]
    [TestCase(AudioFragmentCategory.Technique, "number-1", VoiceTone.Energetic)]
    [TestCase(AudioFragmentCategory.Duration, "20-seconds", VoiceTone.Energetic)]
    [TestCase(AudioFragmentCategory.Instruction, "keep-guard-up", VoiceTone.Energetic)]
    [TestCase(AudioFragmentCategory.Transition, "round-start", VoiceTone.Energetic)]
    [TestCase(AudioFragmentCategory.Transition, "round-end", VoiceTone.Energetic)]
    [TestCase(AudioFragmentCategory.Transition, "thirty-seconds-start", VoiceTone.Energetic)]
    [TestCase(AudioFragmentCategory.Transition, "ten-seconds-left", VoiceTone.Energetic)]
    [TestCase(AudioFragmentCategory.Transition, "finisher", VoiceTone.Energetic)]
    [TestCase(AudioFragmentCategory.Transition, "two-minutes-left", VoiceTone.Normal)]
    [TestCase(AudioFragmentCategory.Transition, "one-minute-left", VoiceTone.Normal)]
    [TestCase(AudioFragmentCategory.Transition, "thirty-seconds-left", VoiceTone.Normal)]
    [TestCase(AudioFragmentCategory.Transition, "twenty-seconds-left", VoiceTone.Normal)]
    [TestCase(AudioFragmentCategory.Transition, "last-round", VoiceTone.Normal)]
    [TestCase(AudioFragmentCategory.Instruction, "breathe", VoiceTone.Normal)]
    [TestCase(AudioFragmentCategory.Feedback, "keep-going", VoiceTone.Normal)]
    [TestCase(AudioFragmentCategory.Feedback, "slowing-down", VoiceTone.Normal)]
    public void For_InARound_IsEnergeticUnlessTheLineOnlyInforms(AudioFragmentCategory category, string name, VoiceTone expected) =>
        Assert.That(PureCoachTone.For(new AudioFragmentKey(category, name), CoachMoment.Round), Is.EqualTo(expected));

    [TestCase(CoachMoment.Easy, VoiceTone.Normal)]
    [TestCase(CoachMoment.CoolDown, VoiceTone.Relaxing)]
    public void For_OutsideRounds_EveryLineHasTheToneOfThePart(CoachMoment moment, VoiceTone expected) =>
        Assert.That(PureAudioVocabulary.FixedKeys().Select(k => PureCoachTone.For(k, moment)), Is.All.EqualTo(expected));
}
