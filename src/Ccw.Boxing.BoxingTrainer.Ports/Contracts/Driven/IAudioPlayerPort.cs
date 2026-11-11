using Ccw.Boxing.BoxingTrainer.Domain.Audio;

namespace Ccw.Boxing.BoxingTrainer.Ports.Contracts.Driven;

/// <summary>
/// External boundary to the platform's audio output. It speaks one semantic fragment at a time: the caller names the
/// fragment by <see cref="AudioFragmentKey"/> and the implementation resolves it to a recording of the active voice pack,
/// so nothing above this port knows file names, formats or whether clips are bundled or downloaded. The returned task
/// completes when the fragment has finished playing, which is how the scheduler guarantees cues never overlap; the
/// scheduler never has two calls in flight. Cancelling the token stops playback immediately and ends the task with
/// <see cref="OperationCanceledException"/>. A fragment the pack cannot play is a failed task (<see cref="InvalidOperationException"/>); the
/// scheduler checks the manifest first, so this means the manifest and the player disagree.
/// </summary>
public interface IAudioPlayerPort
{
    /// <summary>Plays <paramref name="key"/> and completes when playback has finished.</summary>
    /// <param name="key">Semantic fragment to speak.</param>
    /// <param name="cancellationToken">Stops playback.</param>
    Task PlayAsync(AudioFragmentKey key, CancellationToken cancellationToken);
}
