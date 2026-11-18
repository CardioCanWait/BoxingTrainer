using Ccw.Sports.BoxingTrainer.Adapters.Driven.Features.Audio.Infrastructure;
using Ccw.Sports.BoxingTrainer.Domain.Audio;
using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Audio;

[TestFixture]
public sealed class BundledVoicePackAudioManifestAdapterTests
{
    [Test]
    public async Task GetManifestAsync_ReturnsEveryPackKeyAndMeasuredTiming()
    {
        var manifest = await new BundledVoicePackAudioManifestAdapter().GetManifestAsync(CancellationToken.None);
        var techniqueKeys = TechniqueCatalog.Default.All.Select(t => new AudioFragmentKey(AudioFragmentCategory.Technique, t.Id));
        var expectedKeys = PureAudioVocabulary.FixedKeys().Concat(techniqueKeys).ToHashSet();

        Assert.Multiple(() =>
        {
            Assert.That(manifest.VoiceId, Is.EqualTo("en-us/peter-griff"));
            Assert.That(manifest.Locale, Is.EqualTo("en-US"));
            Assert.That(manifest.Keys, Is.EquivalentTo(expectedKeys));
            Assert.That(manifest.Count, Is.EqualTo(72));
            Assert.That(manifest.TryGetTiming(new AudioFragmentKey(AudioFragmentCategory.Technique, "jab"), out var jab), Is.True);
            Assert.That(jab.Duration, Is.EqualTo(TimeSpan.FromMilliseconds(469)));
            Assert.That(jab.LeadingSilence, Is.EqualTo(TimeSpan.FromMilliseconds(30)));
            Assert.That(jab.TrailingSilence, Is.EqualTo(TimeSpan.FromMilliseconds(80)));
        });
    }
}
