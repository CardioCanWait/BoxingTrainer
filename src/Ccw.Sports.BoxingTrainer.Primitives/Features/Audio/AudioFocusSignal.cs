namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;

/// <summary>
/// Platform-neutral description of what the operating system just told the app about its audio output. The Android and iOS adapters translate their
/// native callbacks (audio focus changes, session interruptions, route changes) into these values so that the decision about what to do lives in one
/// tested place, <see cref="PureAudioFocusPolicy"/>.
/// </summary>
public enum AudioFocusSignal
{
    /// <summary>Audio focus (re)gained, or an interruption ended.</summary>
    Gained,

    /// <summary>Another app needs focus briefly and allows the app to keep playing at lower volume.</summary>
    LostTransientMayDuck,

    /// <summary>Another app needs focus briefly and expects silence, for example an incoming call.</summary>
    LostTransient,

    /// <summary>Another app took focus for good, for example a music player starting.</summary>
    Lost,

    /// <summary>An audio session interruption began (call, alarm, Siri).</summary>
    InterruptionBegan,

    /// <summary>The output device went away (headphones unplugged, Bluetooth disconnected) and audio would jump to the speaker.</summary>
    OutputDisconnected,
}
