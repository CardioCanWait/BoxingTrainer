using Ccw.Sports.BoxingTrainer.Domain.Audio;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Audio;

/// <summary>Which recording a manifest picks for a toned key, and where a toned recording is stored.</summary>
[TestFixture]
public sealed class VoiceToneFallbackTests
{
    private static readonly AudioFragmentKey Jab = AudioTestManifests.Technique("jab");

    private static VoiceTone? Resolved(VoiceTone? asked, params VoiceTone?[] recorded)
    {
        var manifest = AudioTestManifests.With([.. recorded.Select(tone => (Jab.WithTone(tone), 400))]);
        Assert.That(manifest.TryResolve(Jab.WithTone(asked), out var key), Is.True);
        return key.Tone;
    }

    [Test]
    public void TryResolve_PrefersTheToneAskedFor() =>
        Assert.That(Resolved(VoiceTone.Calm, VoiceTone.Command, VoiceTone.Calm), Is.EqualTo(VoiceTone.Calm));

    [TestCase(VoiceTone.Calm)]
    [TestCase(VoiceTone.Motivating)]
    [TestCase(VoiceTone.Command)]
    public void TryResolve_UsesTheOnlyRecordingOfASingleTonePack(VoiceTone asked) =>
        Assert.That(Resolved(asked, [null]), Is.Null);

    [Test]
    public void TryResolve_ReplacesAQuietLineWithAShoutOnlyWhenNothingElseExists()
    {
        Assert.Multiple(() =>
        {
            Assert.That(Resolved(VoiceTone.Calm, VoiceTone.Command, VoiceTone.Motivating), Is.EqualTo(VoiceTone.Motivating));
            Assert.That(Resolved(VoiceTone.Calm, VoiceTone.Command), Is.EqualTo(VoiceTone.Command));
        });
    }

    [Test]
    public void TryResolve_WithoutAnyRecordingOfTheLineFails() =>
        Assert.That(AudioTestManifests.Basic().TryResolve(AudioTestManifests.Technique("duck").WithTone(VoiceTone.Calm), out _), Is.False);

    [Test]
    public void Layout_PutsAToneInItsOwnFolder() => Assert.Multiple(() =>
    {
        Assert.That(PureVoicePackLayout.RelativePathWithoutExtension("en-us/graham", Jab.WithTone(VoiceTone.Calm)), Is.EqualTo("voices/en-us/graham/calm/technique/jab"));
        Assert.That(PureVoicePackLayout.RelativePathWithoutExtension("en-us/graham", Jab), Is.EqualTo("voices/en-us/graham/technique/jab"));
        Assert.That(Jab.WithTone(VoiceTone.Calm).Value, Is.EqualTo("technique.jab@calm"));
    });
}
