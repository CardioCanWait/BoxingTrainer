namespace Ccw.Boxing.BoxingTrainer.Primitives.Features.Audio;

/// <summary>
/// Deterministic rule for audio focus and interruption handling shared by the Android and iOS adapters. Spoken coaching is time-critical, so a
/// fragment that was cut off is never resumed later: any loss that expects silence, any interruption and any output disconnect stops playback,
/// while a loss that permits ducking and a regained focus change nothing. Keeping the table here means both platforms behave identically
/// and the behaviour is covered by plain unit tests.
/// </summary>
public static class PureAudioFocusPolicy
{
    /// <summary>Decides what to do when <paramref name="signal"/> arrives.</summary>
    public static AudioFocusAction Decide(AudioFocusSignal signal) => signal switch
    {
        AudioFocusSignal.Gained => AudioFocusAction.Continue,
        AudioFocusSignal.LostTransientMayDuck => AudioFocusAction.Continue,
        AudioFocusSignal.LostTransient => AudioFocusAction.Stop,
        AudioFocusSignal.Lost => AudioFocusAction.Stop,
        AudioFocusSignal.InterruptionBegan => AudioFocusAction.Stop,
        AudioFocusSignal.OutputDisconnected => AudioFocusAction.Stop,
        _ => throw new ArgumentOutOfRangeException(nameof(signal), signal, "Undefined audio focus signal."),
    };

    /// <summary>Short neutral reason used in <c>AudioInterruptedException</c> messages and logs.</summary>
    public static string Describe(AudioFocusSignal signal) => signal switch
    {
        AudioFocusSignal.Gained => "audio focus gained",
        AudioFocusSignal.LostTransientMayDuck => "audio focus lost (may duck)",
        AudioFocusSignal.LostTransient => "audio focus lost temporarily",
        AudioFocusSignal.Lost => "audio focus lost",
        AudioFocusSignal.InterruptionBegan => "audio session interrupted",
        AudioFocusSignal.OutputDisconnected => "audio output disconnected",
        _ => throw new ArgumentOutOfRangeException(nameof(signal), signal, "Undefined audio focus signal."),
    };
}
