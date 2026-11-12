using Ccw.Boxing.BoxingTrainer.Adapters.Driven.Features.Audio.Infrastructure;
using NUnit.Framework;

namespace Ccw.Boxing.BoxingTrainer.Tests.Unit.Features.Audio;

[TestFixture]
public sealed class NoVoicePackAudioManifestAdapterTests
{
    [Test]
    public async Task GetManifestAsync_ReturnsAnEmptyManifest()
    {
        var manifest = await new NoVoicePackAudioManifestAdapter().GetManifestAsync(CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(manifest.Count, Is.Zero);
            Assert.That(manifest.VoiceId, Is.EqualTo(NoVoicePackAudioManifestAdapter.VoiceId));
        });
    }
}
