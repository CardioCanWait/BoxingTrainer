using Ccw.Sports.BoxingTrainer.Domain.Audio;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Audio;

[TestFixture]
public sealed class PureVoicePackLayoutTests
{
    private static AudioFragmentKey Jab => new(AudioFragmentCategory.Technique, "jab");

    [Test]
    public void RelativePath_UsesManifestAssetFolder()
        => Assert.That(PureVoicePackLayout.RelativePathWithoutExtension("en-us/peter-griff", Jab), Is.EqualTo("voices/en-us/peter-griff/technique/jab"));

    [Test]
    public void Candidates_ListEveryExtensionInPreferenceOrder()
        => Assert.That(PureVoicePackLayout.Candidates("en-us/peter-griff", Jab), Is.EqualTo(new[]
        {
            "voices/en-us/peter-griff/technique/jab.m4a", "voices/en-us/peter-griff/technique/jab.mp3", "voices/en-us/peter-griff/technique/jab.ogg", "voices/en-us/peter-griff/technique/jab.wav",
        }));

    [TestCase("")]
    [TestCase(".hidden")]
    [TestCase("..")]
    [TestCase("a/b")]
    [TestCase("en-us/../speaker")]
    [TestCase("en-us//speaker")]
    [TestCase("en-us/speaker/extra")]
    [TestCase("en-us/.hidden")]
    [TestCase("en-us/..")]
    [TestCase("en-us/a\\b")]
    [TestCase("en-us/with space")]
    [TestCase("en-us/ünicode")]
    [TestCase("a\\b")]
    [TestCase("../etc")]
    [TestCase("with space")]
    [TestCase("ünicode")]
    public void UnsafeAssetFolder_IsRejected(string voiceId)
    {
        Assert.That(PureVoicePackLayout.IsSafeAssetFolder(voiceId), Is.False);
        Assert.Throws<ArgumentException>(() => PureVoicePackLayout.RelativePathWithoutExtension(voiceId, Jab));
    }

    [Test]
    public void OverlongAssetFolder_IsRejected()
        => Assert.That(PureVoicePackLayout.IsSafeAssetFolder($"en-us/{new string('a', 60)}"), Is.False);
}
