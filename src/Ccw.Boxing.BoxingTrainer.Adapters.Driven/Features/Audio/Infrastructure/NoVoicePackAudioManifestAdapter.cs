using Ccw.Boxing.BoxingTrainer.Domain.Audio;
using Ccw.Boxing.BoxingTrainer.Ports.Contracts.Driven;

namespace Ccw.Boxing.BoxingTrainer.Adapters.Driven.Features.Audio.Infrastructure;

/// <summary>
/// Placeholder <see cref="IAudioManifestPort"/> used until voice packs exist: it reports an empty manifest, which the port contract defines as
/// "no voice pack installed", so the audio scheduler classifies every cue as unspeakable and the workout carries on silently instead of failing.
/// A later story that ships or downloads voice packs replaces this registration with an adapter that reads the active pack's manifest.
/// </summary>
public sealed class NoVoicePackAudioManifestAdapter : IAudioManifestPort
{
    /// <summary>Identifier of the empty manifest.</summary>
    public const string VoiceId = "none";

    /// <inheritdoc />
    public ValueTask<AudioManifest> GetManifestAsync(CancellationToken cancellationToken)
        => ValueTask.FromResult(new AudioManifest(VoiceId, "en", []));
}
