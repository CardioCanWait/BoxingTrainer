using Ccw.Sports.BoxingTrainer.Domain.Audio;

namespace Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;

/// <summary>
/// External boundary to the platform's audio output. It speaks one semantic fragment at a time: the caller supplies the
/// selected pack manifest and fragment (<see cref="AudioFragmentKey"/>), and the implementation
/// resolves that pair to a recording, so nothing above this port knows file names, formats or whether clips are bundled or
/// downloaded. Naming the pack on every call keeps all fragments of one cue in the pack whose manifest was used to measure
/// it, even if the user switches language or a download finishes while the cue is playing; an adapter must never substitute
/// the currently active pack for the named one. The returned task
/// completes when the fragment has finished playing, which is how the scheduler guarantees cues never overlap; the
/// scheduler never has two calls in flight. Cancelling the token stops playback immediately and ends the task with
/// <see cref="OperationCanceledException"/>. A pack that is no longer installed or a fragment it cannot play is a failed task (<see cref="InvalidOperationException"/>); the
/// scheduler checks the manifest first, so this means the manifest and the player disagree.
/// </summary>
public interface IAudioPlayerPort
{
    /// <summary>Plays <paramref name="key"/> from <paramref name="manifest"/> and completes when playback has finished.</summary>
    /// <param name="manifest">Selected pack descriptor, including its opaque id and asset folder.</param>
    /// <param name="key">Semantic fragment to speak.</param>
    /// <param name="speed">How much faster than recorded to play it, the pitch kept; 1 is as recorded.</param>
    /// <param name="cancellationToken">Stops playback.</param>
    Task PlayAsync(AudioManifest manifest, AudioFragmentKey key, double speed, CancellationToken cancellationToken);

    /// <summary>Plays one bundled, nonverbal app effect and completes when it ends.</summary>
    /// <param name="cue">The semantic effect to play.</param>
    /// <param name="cancellationToken">Stops playback.</param>
    Task PlayEffectAsync(AudioEffectCue cue, CancellationToken cancellationToken);

    /// <summary>
    /// Announces the fragment that will probably be played next, so a player that is slow to start can get it ready while the current one is still playing. Only a
    /// hint: it may be ignored, never fails, and the fragment may never be played.
    /// </summary>
    /// <param name="manifest">Selected pack descriptor of the fragment.</param>
    /// <param name="key">Semantic fragment expected next.</param>
    void Prepare(AudioManifest manifest, AudioFragmentKey key)
    {
    }

    /// <summary>Releases what <see cref="Prepare"/> got ready and was not played; the scheduler asks this when a cue ends. Never fails.</summary>
    void DiscardPrepared()
    {
    }
}
