using Ccw.Sports.BoxingTrainer.Domain.Audio;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;

/// <summary>Stable timing and bundled filename for the app's nonverbal audio effects.</summary>
public static class PureAudioEffect
{
    /// <summary>The duration of an app-owned effect.</summary>
    public static TimeSpan Duration(AudioEffectCue cue) => cue switch
    {
        AudioEffectCue.CombinationChange => TimeSpan.FromMilliseconds(485),
        AudioEffectCue.SimpleReload => TimeSpan.FromMilliseconds(700),
        AudioEffectCue.ElectronicBeep => TimeSpan.FromMilliseconds(600),
        AudioEffectCue.SoftBeep => TimeSpan.FromMilliseconds(380),
        _ => throw new ArgumentOutOfRangeException(nameof(cue), cue, "The audio effect is not supported."),
    };

    /// <summary>The bundled asset name for an audio effect.</summary>
    public static string FileName(AudioEffectCue cue) => cue switch
    {
        // “Pump Shotgun Rack Slide” by dasBUTCHER84, SFX Free, CC0 1.0; source and license: https://sfxfree.com/sound/fs-449614-pump-shotgun-rack-slide
        AudioEffectCue.CombinationChange => "pump-shotgun-rack-slide.mp3",
        AudioEffectCue.SimpleReload => "reload-simple.mp3",
        AudioEffectCue.ElectronicBeep => "combination-beep-one.mp3",
        AudioEffectCue.SoftBeep => "combination-beep-two.mp3",
        _ => throw new ArgumentOutOfRangeException(nameof(cue), cue, "The audio effect is not supported."),
    };
}
