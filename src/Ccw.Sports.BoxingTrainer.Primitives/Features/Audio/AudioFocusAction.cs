namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;

/// <summary>What an audio adapter does in response to an <see cref="AudioFocusSignal"/>.</summary>
public enum AudioFocusAction
{
    /// <summary>Leave playback as it is.</summary>
    Continue,

    /// <summary>Stop the current fragment now and fail it as interrupted; never resume it.</summary>
    Stop,
}
