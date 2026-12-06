using Ccw.Sports.BoxingTrainer.Adapters.Driven.Features.Audio.Infrastructure;
using Ccw.Sports.BoxingTrainer.Domain.Audio;
using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Audio;

[TestFixture]
public sealed class BundledVoicePackAudioManifestAdapterTests
{
    /// <summary>Exercises added after the Peter Griff pack was closed for new recordings (BXT-47, BXT-46); they are recorded with Graham only.</summary>
    private static readonly string[] NotRecordedByTheClosedPack =
    [
        "torso-twists", "bodyweight-squats", "neck-rolls", "shoulder-rolls", "chest-stretch", "upper-back-stretch", "standing-forward-fold", "wide-leg-fold",
        "plank", "cat-cow", "cobra-stretch", "childs-pose", "butterfly-stretch", "knees-to-chest", "deep-breathing",
        "march-high-knees", "arm-swings", "wrist-circles", "knee-circles", "side-bends", "forward-lunges", "side-lunges", "inchworms", "butt-kicks", "side-shuffles",
        "imaginary-jump-rope",
    ];

    [Test]
    public async Task GetManifestAsync_ForTheClosedPack_ReturnsEveryPackKeyAndMeasuredTiming()
    {
        var manifest = await new BundledVoicePackAudioManifestAdapter().GetManifestAsync("drama3-peter-griff-en-us-v1", CancellationToken.None);
        var techniqueKeys = TechniqueCatalog.Default.All.Where(t => !PureSpokenTechniques.IsSided(t.Id) && !NotRecordedByTheClosedPack.Contains(t.Id)).Select(t => new AudioFragmentKey(AudioFragmentCategory.Technique, t.Id));
        var expectedKeys = PureAudioVocabulary.FixedKeys().Except(PureAudioVocabulary.MiddleRoundKeys()).Concat(techniqueKeys).Concat(PureAudioVocabulary.SpokenVariantKeys()).ToHashSet();

        Assert.Multiple(() =>
        {
            Assert.That(manifest.VoiceId, Is.EqualTo("drama3-peter-griff-en-us-v1"));
            Assert.That(manifest.Locale, Is.EqualTo("en-US"));
            Assert.That(manifest.AssetFolder, Is.EqualTo("en-us/peter-griff"));
            Assert.That(manifest.Keys.Select(k => k.Line).Distinct(), Is.EquivalentTo(expectedKeys));
            Assert.That(manifest.Keys.Select(k => k.Tone), Is.All.EqualTo(VoiceTone.Energetic));
            Assert.That(manifest.Count, Is.EqualTo(122));
            Assert.That(manifest.TryGetTiming(new AudioFragmentKey(AudioFragmentCategory.Technique, "jab"), out var jab), Is.True);
            Assert.That(jab.Duration, Is.EqualTo(TimeSpan.FromMilliseconds(469)));
            Assert.That(jab.LeadingSilence, Is.EqualTo(TimeSpan.FromMilliseconds(30)));
            Assert.That(jab.TrailingSilence, Is.EqualTo(TimeSpan.FromMilliseconds(80)));
        });
    }

    [Test]
    public async Task GetManifestAsync_ReusesTheImmutableBundledManifest()
    {
        var adapter = new BundledVoicePackAudioManifestAdapter();
        var first = await adapter.GetManifestAsync(null, CancellationToken.None);
        var second = await adapter.GetManifestAsync(null, CancellationToken.None);

        Assert.That(second, Is.SameAs(first));
    }

    [Test]
    public async Task TheDefaultVoice_IsGrahamAndComesFirst()
    {
        var adapter = new BundledVoicePackAudioManifestAdapter();
        var voices = await adapter.ListVoicesAsync(CancellationToken.None);
        var manifest = await adapter.GetManifestAsync(null, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(voices[0].Speaker, Is.EqualTo("Graham"));
            Assert.That(manifest.VoiceId, Is.EqualTo("drama3-graham-en-us-v1"));
            Assert.That(manifest.AssetFolder, Is.EqualTo("en-us/graham"));
            Assert.That(manifest.Keys.Select(k => k.Tone).Distinct(), Is.EquivalentTo(Enum.GetValues<VoiceTone>().Cast<VoiceTone?>()));
        });
    }

    [Test]
    public async Task ListVoicesAsync_ListsEveryVoicePackFolder()
    {
        var voices = await new BundledVoicePackAudioManifestAdapter().ListVoicesAsync(CancellationToken.None);
        var manifests = Directory.GetFiles(Path.Combine(FindRepositoryRoot().FullName, "src", "VoicePacks"), "audio-manifest.json", SearchOption.AllDirectories);

        Assert.That(voices, Has.Count.EqualTo(manifests.Length));
        Assert.That(voices.Select(v => (v.VoiceId, v.Speaker, v.Locale)), Does.Contain(("drama3-peter-griff-en-us-v1", "Coach 1", "en-US")));
    }

    [Test]
    public async Task GetManifestAsync_ForAVoiceNoLongerShipped_FallsBackToAShippedOne()
    {
        var adapter = new BundledVoicePackAudioManifestAdapter();
        var voices = await adapter.ListVoicesAsync(CancellationToken.None);

        var manifest = await adapter.GetManifestAsync("gone", CancellationToken.None);

        Assert.That(manifest.VoiceId, Is.EqualTo(voices[0].VoiceId));
    }

    private static DirectoryInfo FindRepositoryRoot()
    {
        for (var directory = new DirectoryInfo(TestContext.CurrentContext.TestDirectory); directory is not null; directory = directory.Parent)
        {
            if (Directory.Exists(Path.Combine(directory.FullName, "src", "Ccw.Sports.BoxingTrainer.Maui")))
            {
                return directory;
            }
        }

        throw new DirectoryNotFoundException("Could not locate the BoxingTrainer repository root from the test output directory.");
    }
}
