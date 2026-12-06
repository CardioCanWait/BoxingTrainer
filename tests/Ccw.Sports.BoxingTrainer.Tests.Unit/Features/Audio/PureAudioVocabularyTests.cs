using Ccw.Sports.BoxingTrainer.Domain.Audio;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Audio;

[TestFixture]
public sealed class PureAudioVocabularyTests
{
    [Test]
    public void ForTechnique_UsesTechniqueId() =>
        Assert.That(PureAudioVocabulary.ForTechnique(new TechniqueCall("rear-low-kick", TechniqueCategory.Kick)).Value, Is.EqualTo("technique.rear-low-kick"));

    [Test]
    public void ForTechnique_IgnoresLimbAndLevel() =>
        Assert.That(
            PureAudioVocabulary.ForTechnique(new TechniqueCall("jab", TechniqueCategory.Punch, StanceLimb.LeadHand, TargetLevel.High)),
            Is.EqualTo(PureAudioVocabulary.ForTechnique(new TechniqueCall("jab", TechniqueCategory.Punch))));

    [Test]
    public void ForTechnique_NonKebabId_Throws() =>
        Assert.Throws<DomainValidationException>(() => PureAudioVocabulary.ForTechnique(new TechniqueCall("Jab Cross", TechniqueCategory.Punch)));

    [TestCase(30, "duration.30-seconds")]
    [TestCase(60, "duration.1-minute")]
    [TestCase(120, "duration.2-minutes")]
    public void TryForDuration_Announced_ReturnsWholePhraseKey(int seconds, string expected)
    {
        Assert.Multiple(() =>
        {
            Assert.That(PureAudioVocabulary.TryForDuration(TimeSpan.FromSeconds(seconds), out var key), Is.True);
            Assert.That(key.Value, Is.EqualTo(expected));
        });
    }

    [Test]
    public void TryForDuration_Unsupported_ReturnsFalse() =>
        Assert.That(PureAudioVocabulary.TryForDuration(TimeSpan.FromSeconds(31), out _), Is.False);

    [Test]
    public void AnnouncedDurationValues_AllHaveKeys() =>
        Assert.That(PureAudioVocabulary.AnnouncedDurationValues().All(d => PureAudioVocabulary.TryForDuration(d, out _)), Is.True);

    [Test]
    public void SpokenVariantKeys_AreThirtyThreeDistinctTechniqueKeys()
    {
        var keys = PureAudioVocabulary.SpokenVariantKeys();

        Assert.Multiple(() =>
        {
            Assert.That(keys, Has.Count.EqualTo(33));
            Assert.That(keys.Distinct().Count(), Is.EqualTo(33));
            Assert.That(keys.Select(k => k.Category), Is.All.EqualTo(AudioFragmentCategory.Technique));
        });
    }

    [Test]
    public void EveryCue_HasAUniqueKey()
    {
        var keys = PureAudioVocabulary.FixedKeys();

        Assert.Multiple(() =>
        {
            Assert.That(keys.Distinct().Count(), Is.EqualTo(keys.Count));
            Assert.That(keys.Count, Is.EqualTo(
                Enum.GetValues<AudioInstructionCue>().Length + Enum.GetValues<AudioTransitionCue>().Length +
                Enum.GetValues<AudioFeedbackCue>().Length + PureAudioVocabulary.AnnouncedDurationValues().Count + PureCoachLines.NewKeys().Count +
                PureAudioVocabulary.MiddleRoundKeys().Count));
            Assert.That(keys.Select(k => k.Category).Distinct(), Is.EquivalentTo(new[]
            {
                AudioFragmentCategory.Instruction, AudioFragmentCategory.Transition, AudioFragmentCategory.Feedback, AudioFragmentCategory.Duration,
            }));
        });
    }

    [Test]
    public void ForUndefinedCue_Throws() =>
        Assert.Throws<InvalidOperationException>(() => PureAudioVocabulary.ForFeedback((AudioFeedbackCue)99));

    [Test]
    public void TechniqueKeys_AreDistinctInFirstSeenOrder()
    {
        var keys = PureAudioVocabulary.TechniqueKeys([
            new TechniqueCall("jab", TechniqueCategory.Punch), new TechniqueCall("cross", TechniqueCategory.Punch), new TechniqueCall("jab", TechniqueCategory.Punch, StanceLimb.LeadHand)]);

        Assert.That(keys.Select(k => k.Value), Is.EqualTo(new[] { "technique.jab", "technique.cross" }));
    }
}
