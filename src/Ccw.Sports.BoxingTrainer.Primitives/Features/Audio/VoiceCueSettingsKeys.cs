namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;

/// <summary>The app-settings keys under which the coach settings store the user's choices.</summary>
public static class VoiceCueSettingsKeys
{
    /// <summary>How the coach calls techniques: <c>names</c> (the default) or <c>numbers</c>.</summary>
    public const string CueStyle = "voice_cue_style";

    /// <summary>The selected nonverbal cue for a changed combination.</summary>
    public const string CombinationEffect = "VoiceCues.CombinationEffect";

    /// <summary>The id of the chosen coach voice.</summary>
    public const string Voice = "VoiceCues.Voice";
}
