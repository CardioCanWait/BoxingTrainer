namespace Ccw.Sports.BoxingTrainer.Domain.Audio;

/// <summary>
/// Importance of a spoken cue. When several cues are waiting, the scheduler plays the highest priority first (first in,
/// first out within a priority). Priority never interrupts a cue that is already playing; only an explicit stop does.
/// </summary>
public enum AudioCuePriority
{
    /// <summary>Optional colour such as encouragement; first to be dropped when stale.</summary>
    Low = 0,

    /// <summary>Ordinary technique calls and instructions.</summary>
    Normal = 1,

    /// <summary>Structural cues that must not wait behind chatter, such as round start and end.</summary>
    High = 2,
}
