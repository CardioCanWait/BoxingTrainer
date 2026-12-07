using Ccw.Sports.BoxingTrainer.Adapters.Driven.Features.Audio.Infrastructure;
using Ccw.Sports.BoxingTrainer.Domain.Audio;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Audio;

[TestFixture]
public sealed class BundledVoicePackAudioManifestAdapterTests
{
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
        Assert.That(voices.Select(v => v.VoiceId), Does.Not.Contain("drama3-peter-griff-en-us-v1"));
    }

    [Test]
    public async Task GetManifestAsync_ForAVoiceNoLongerShipped_FallsBackToAShippedOne()
    {
        var adapter = new BundledVoicePackAudioManifestAdapter();
        var voices = await adapter.ListVoicesAsync(CancellationToken.None);

        var manifest = await adapter.GetManifestAsync("drama3-peter-griff-en-us-v1", CancellationToken.None);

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
