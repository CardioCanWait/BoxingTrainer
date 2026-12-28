namespace Ccw.Sports.BoxingTrainer.Domain.Audio;

/// <summary>Closed set of nonverbal, app-owned audio effects that can precede a spoken cue.</summary>
public enum AudioEffectCue
{
    /// <summary>A brief pump-action rack cue before a called combination.</summary>
    CombinationChange = 1,

    /// <summary>A simple reload sound.</summary>
    SimpleReload = 2,

    /// <summary>A short electronic alert.</summary>
    ElectronicBeep = 3,

    /// <summary>A second electronic alert.</summary>
    SoftBeep = 4,
}
