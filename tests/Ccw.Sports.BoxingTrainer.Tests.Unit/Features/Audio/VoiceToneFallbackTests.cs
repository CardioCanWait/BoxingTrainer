using Ccw.Sports.BoxingTrainer.Domain.Audio;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Audio;

/// <summary>Which recording a manifest picks for a key with a tone and take, and where such a recording is stored.</summary>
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
        Assert.That(Resolved(VoiceTone.Normal, VoiceTone.Energetic, VoiceTone.Normal), Is.EqualTo(VoiceTone.Normal));

    [Test]
    public void TryResolve_ReplacesAQuietLineWithACommandOnlyWhenNothingElseExists() => Assert.Multiple(() =>
    {
        Assert.That(Resolved(VoiceTone.Relaxing, VoiceTone.Energetic, VoiceTone.Normal), Is.EqualTo(VoiceTone.Normal));
        Assert.That(Resolved(VoiceTone.Relaxing, VoiceTone.Energetic), Is.EqualTo(VoiceTone.Energetic));
    });

    [Test]
    public void HasTone_IsTrueOnlyForTheVeryToneOrAKeyWithoutOne()
    {
        var manifest = AudioTestManifests.With((Jab.WithTone(VoiceTone.Energetic), 400));

        Assert.Multiple(() =>
        {
            Assert.That(manifest.HasTone(Jab), Is.True);
            Assert.That(manifest.HasTone(Jab.WithTone(VoiceTone.Energetic)), Is.True);
            Assert.That(manifest.HasTone(Jab.WithTone(VoiceTone.Normal)), Is.False);
        });
    }

    [Test]
    public void Takes_ListsTheWordingsOfTheToneAndAKeyWithoutATakeIsTimedByTheLongest()
    {
        var normal = Jab.WithTone(VoiceTone.Normal);
        var manifest = AudioTestManifests.With((normal.WithTake(2), 700), (normal.WithTake(1), 400), (Jab.WithTone(VoiceTone.Energetic).WithTake(1), 900));

        Assert.Multiple(() =>
        {
            Assert.That(manifest.Takes(normal).Select(k => k.Take), Is.EqualTo(new int?[] { 1, 2 }));
            Assert.That(manifest.TryGetTiming(normal, out var longest) ? longest.Duration.TotalMilliseconds : 0, Is.EqualTo(700));
            Assert.That(manifest.TryGetTiming(normal.WithTake(1), out var first) ? first.Duration.TotalMilliseconds : 0, Is.EqualTo(400));
        });
    }

    [Test]
    public void TryResolve_WithoutAnyRecordingOfTheLineFails() =>
        Assert.That(AudioTestManifests.Basic().TryResolve(AudioTestManifests.Technique("duck").WithTone(VoiceTone.Normal), out _), Is.False);

    [Test]
    public void Layout_PutsAToneAndATakeInTheirOwnFolders() => Assert.Multiple(() =>
    {
        var take = Jab.WithTone(VoiceTone.Normal).WithTake(2);
        Assert.That(PureVoicePackLayout.RelativePathWithoutExtension("en-us/graham", take), Is.EqualTo("voices/en-us/graham/normal/technique/jab/2"));
        Assert.That(PureVoicePackLayout.RelativePathWithoutExtension("en-us/graham", Jab), Is.EqualTo("voices/en-us/graham/technique/jab"));
        Assert.That(take.Value, Is.EqualTo("technique.jab@normal#2"));
    });
}
