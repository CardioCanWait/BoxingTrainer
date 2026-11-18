using Ccw.Sports.BoxingTrainer.Domain.Audio;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Audio;

[TestFixture]
public sealed class PureVoicePackLayoutTests
{
    private static AudioFragmentKey Jab => new(AudioFragmentCategory.Technique, "jab");

    [Test]
    public void RelativePath_UsesVoiceCategoryAndName()
        => Assert.That(PureVoicePackLayout.RelativePathWithoutExtension("en-US.coach_1", Jab), Is.EqualTo("voices/en-US.coach_1/technique/jab"));

    [Test]
    public void RelativePath_LanguageAndSpeakerId_UsesNestedFolders()
        => Assert.That(PureVoicePackLayout.RelativePathWithoutExtension("en-us/peter-griff", Jab), Is.EqualTo("voices/en-us/peter-griff/technique/jab"));

    [Test]
    public void Candidates_ListEveryExtensionInPreferenceOrder()
        => Assert.That(PureVoicePackLayout.Candidates("en", Jab), Is.EqualTo(new[]
        {
            "voices/en/technique/jab.m4a", "voices/en/technique/jab.mp3", "voices/en/technique/jab.ogg", "voices/en/technique/jab.wav",
        }));

    [TestCase("")]
    [TestCase(".hidden")]
    [TestCase("..")]
    [TestCase("a/b")]
    [TestCase("en-us/../speaker")]
    [TestCase("en-us//speaker")]
    [TestCase("en-us/speaker/extra")]
    [TestCase("a\\b")]
    [TestCase("../etc")]
    [TestCase("with space")]
    [TestCase("ünicode")]
    public void UnsafeVoiceId_IsRejected(string voiceId)
    {
        Assert.That(PureVoicePackLayout.IsSafeVoiceId(voiceId), Is.False);
        Assert.Throws<ArgumentException>(() => PureVoicePackLayout.RelativePathWithoutExtension(voiceId, Jab));
    }

    [Test]
    public void OverlongVoiceId_IsRejected()
        => Assert.That(PureVoicePackLayout.IsSafeVoiceId(new string('a', 65)), Is.False);
}
