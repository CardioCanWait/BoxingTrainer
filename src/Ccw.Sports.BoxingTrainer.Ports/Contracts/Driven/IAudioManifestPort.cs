using Ccw.Sports.BoxingTrainer.Domain.Audio;

namespace Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;

/// <summary>
/// External boundary that lists the available voices and supplies the <see cref="AudioManifest"/> of the one chosen for workouts. Selection belongs in
/// the app's settings, outside a running workout, so it remains fixed for the duration of a workout. Callers fetch the manifest per cue and play
/// every fragment of that cue with the returned manifest (see <see cref="IAudioPlayerPort"/>). Implementations return
/// a manifest even when no voice pack is installed (an empty one), so callers see "cannot speak" through missing
/// fragments rather than exceptions.
/// </summary>
public interface IAudioManifestPort
{
    /// <summary>Returns every available voice, the default voice first and the others ordered by voice id.</summary>
    ValueTask<IReadOnlyList<VoicePackInfo>> ListVoicesAsync(CancellationToken cancellationToken);

    /// <summary>Returns the manifest of the voice <paramref name="voiceId"/>, or of the default (first available) voice when it is null or no longer available.</summary>
    ValueTask<AudioManifest> GetManifestAsync(string? voiceId, CancellationToken cancellationToken);
}
