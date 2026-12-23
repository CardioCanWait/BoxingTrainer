namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;

/// <summary>Names the local app preferences that store the silence after a called combination.</summary>
public static class CallPauseSettingsKeys
{
    /// <summary>Preference key for the base pause in milliseconds.</summary>
    public const string BaseMilliseconds = "coach.callPauseBaseMilliseconds";

    /// <summary>Preference key for the extra pause per strike in milliseconds.</summary>
    public const string PerStrikeMilliseconds = "coach.callPausePerStrikeMilliseconds";
}
