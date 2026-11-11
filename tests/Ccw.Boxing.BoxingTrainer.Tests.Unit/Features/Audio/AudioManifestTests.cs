using Ccw.Boxing.BoxingTrainer.Domain.Audio;
using Ccw.Boxing.BoxingTrainer.Domain.Workouts;
using NUnit.Framework;

namespace Ccw.Boxing.BoxingTrainer.Tests.Unit.Features.Audio;

[TestFixture]
public sealed class AudioManifestTests
{
    private static AudioFragmentKey Key(string name) => new(AudioFragmentCategory.Technique, name);

    private static AudioFragmentTiming Timing(int ms = 500) => new(TimeSpan.FromMilliseconds(ms), TimeSpan.FromMilliseconds(50), TimeSpan.FromMilliseconds(100));

    [TestCase("jab", "technique.jab")]
    [TestCase("rear-low-kick", "technique.rear-low-kick")]
    public void Key_Value_IsCategoryDotName(string name, string expected) =>
        Assert.That(Key(name).Value, Is.EqualTo(expected));

    [TestCase("")]
    [TestCase("Jab")]
    [TestCase("-jab")]
    [TestCase("jab-")]
    [TestCase("a--b")]
    [TestCase("a b")]
    [TestCase("a.b")]
    public void Key_InvalidName_Throws(string name) =>
        Assert.Throws<DomainValidationException>(() => Key(name));

    [Test]
    public void Key_UndefinedCategory_Throws() =>
        Assert.Throws<DomainValidationException>(() => new AudioFragmentKey((AudioFragmentCategory)99, "x"));

    [Test]
    public void Key_Equality_IsStructural() =>
        Assert.That(Key("jab"), Is.EqualTo(Key("jab")));

    [Test]
    public void Timing_SpeechDuration_ExcludesSilence() =>
        Assert.That(Timing().SpeechDuration, Is.EqualTo(TimeSpan.FromMilliseconds(350)));

    [Test]
    public void Timing_InvalidValues_Throw()
    {
        Assert.Multiple(() =>
        {
            Assert.Throws<DomainValidationException>(() => new AudioFragmentTiming(TimeSpan.Zero));
            Assert.Throws<DomainValidationException>(() => new AudioFragmentTiming(TimeSpan.FromSeconds(1), TimeSpan.FromMilliseconds(-1)));
            Assert.Throws<DomainValidationException>(() => new AudioFragmentTiming(TimeSpan.FromSeconds(1), TimeSpan.FromMilliseconds(500), TimeSpan.FromMilliseconds(500)));
        });
    }

    [Test]
    public void Manifest_LookupAndMissing()
    {
        var manifest = new AudioManifest("v1", "en-US", [KeyValuePair.Create(Key("jab"), Timing()), KeyValuePair.Create(Key("cross"), Timing(600))]);

        Assert.Multiple(() =>
        {
            Assert.That(manifest.Count, Is.EqualTo(2));
            Assert.That(manifest.Contains(Key("jab")), Is.True);
            Assert.That(manifest.TryGetTiming(Key("cross"), out var t) && t.Duration == TimeSpan.FromMilliseconds(600), Is.True);
            Assert.That(manifest.TryGetTiming(Key("hook"), out _), Is.False);
            Assert.That(manifest.FindMissing([Key("hook"), Key("jab"), Key("hook"), Key("kick")]), Is.EqualTo(new[] { Key("hook"), Key("kick") }));
        });
    }

    [Test]
    public void Manifest_DuplicateKey_Throws() =>
        Assert.Throws<DomainValidationException>(() => new AudioManifest("v1", "en", [KeyValuePair.Create(Key("jab"), Timing()), KeyValuePair.Create(Key("jab"), Timing())]));

    [Test]
    public void Manifest_BlankVoiceOrLocale_Throws()
    {
        Assert.Multiple(() =>
        {
            Assert.Throws<DomainValidationException>(() => new AudioManifest(" ", "en", []));
            Assert.Throws<DomainValidationException>(() => new AudioManifest("v", "", []));
        });
    }

    [TestCase("en")]
    [TestCase("en-US")]
    [TestCase("zh-Hans-CN")]
    [TestCase("fil")]
    public void Manifest_WellFormedLocale_IsAccepted(string locale) =>
        Assert.That(new AudioManifest("v", locale, []).Locale, Is.EqualTo(locale));

    [TestCase("not a locale")]
    [TestCase("en_US")]
    [TestCase("e")]
    [TestCase("en-")]
    [TestCase("en--US")]
    [TestCase("12")]
    public void Manifest_MalformedLocale_Throws(string locale) =>
        Assert.Throws<DomainValidationException>(() => new AudioManifest("v", locale, []));

    [Test]
    public void Manifest_SnapshotsEntries()
    {
        var source = new List<KeyValuePair<AudioFragmentKey, AudioFragmentTiming>> { KeyValuePair.Create(Key("jab"), Timing()) };
        var manifest = new AudioManifest("v", "en", source);
        source.Add(KeyValuePair.Create(Key("cross"), Timing()));

        Assert.That(manifest.Count, Is.EqualTo(1));
    }
}
