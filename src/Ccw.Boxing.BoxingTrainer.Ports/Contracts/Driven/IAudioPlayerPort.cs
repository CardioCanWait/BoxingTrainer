using Ccw.Boxing.BoxingTrainer.Domain.Audio;

namespace Ccw.Boxing.BoxingTrainer.Ports.Contracts.Driven;

/// <summary>
/// External boundary to the platform's audio output. It speaks one semantic fragment at a time: the caller names the
/// voice pack (<see cref="AudioManifest.VoiceId"/>) and the fragment (<see cref="AudioFragmentKey"/>), and the implementation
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
    /// <summary>Plays <paramref name="key"/> from the voice pack <paramref name="voiceId"/> and completes when playback has finished.</summary>
    /// <param name="voiceId">Identifier of the voice pack the fragment must come from.</param>
    /// <param name="key">Semantic fragment to speak.</param>
    /// <param name="cancellationToken">Stops playback.</param>
    Task PlayAsync(string voiceId, AudioFragmentKey key, CancellationToken cancellationToken);
}
