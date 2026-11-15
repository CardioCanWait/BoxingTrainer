namespace Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;

/// <summary>
/// Thrown by <see cref="IAudioPlayerPort.PlayAsync"/> when the operating system took the audio output away mid-fragment: a phone call or
/// another app took audio focus, an interruption began, or the headphones or Bluetooth device the audio was routed to disconnected.
/// The adapter has already stopped playback and will not resume it, so the scheduler reports the cue as failed and later cues start fresh
/// instead of speaking stale instructions. It derives from <see cref="InvalidOperationException"/> to stay within the failure contract of the port.
/// </summary>
public sealed class AudioInterruptedException : InvalidOperationException
{
    /// <summary>Creates the exception with a short platform-neutral reason such as "audio focus lost".</summary>
    public AudioInterruptedException(string reason)
        : base($"Audio playback was interrupted: {reason}")
    {
    }
}
