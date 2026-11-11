using Ccw.Boxing.BoxingTrainer.Domain.Audio;

namespace Ccw.Boxing.BoxingTrainer.Ports.Contracts.Driven;

/// <summary>
/// External boundary that supplies the <see cref="AudioManifest"/> of the currently active voice pack (bundled or
/// downloaded, in the user's language). The pack can change between calls when the user switches language or a download
/// finishes, so callers fetch the manifest per cue instead of caching it and play every fragment of that cue with the manifest's <see cref="AudioManifest.VoiceId"/> (see <see cref="IAudioPlayerPort"/>). Implementations return a manifest even when no
/// voice pack is installed (an empty one), so callers see "cannot speak" through missing fragments rather than exceptions.
/// </summary>
public interface IAudioManifestPort
{
    /// <summary>Returns the manifest of the active voice pack.</summary>
    ValueTask<AudioManifest> GetManifestAsync(CancellationToken cancellationToken);
}
