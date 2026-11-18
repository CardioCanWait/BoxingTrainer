using Ccw.Sports.BoxingTrainer.Domain.Audio;

namespace Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;

/// <summary>
/// External boundary that supplies the <see cref="AudioManifest"/> selected for workouts. Selection belongs in the
/// pre-workout menu and must remain fixed for the duration of a workout. Callers fetch the manifest per cue and play
/// every fragment of that cue with the returned manifest (see <see cref="IAudioPlayerPort"/>). Implementations return
/// a manifest even when no voice pack is installed (an empty one), so callers see "cannot speak" through missing
/// fragments rather than exceptions.
/// </summary>
public interface IAudioManifestPort
{
    /// <summary>Returns the manifest of the active voice pack.</summary>
    ValueTask<AudioManifest> GetManifestAsync(CancellationToken cancellationToken);
}
