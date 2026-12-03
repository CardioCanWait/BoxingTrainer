namespace Ccw.Sports.BoxingTrainer.Domain.Audio;

/// <summary>
/// How a recorded line is delivered. A voice pack may record one line in several tones; which one is wanted at a moment of the workout is decided by the tone
/// table in Primitives, and the tone travels with the <see cref="AudioFragmentKey"/> to the player.
/// </summary>
public enum VoiceTone
{
    /// <summary>Friendly, calm and explanatory, at conversational volume: the warm-up, rests and the announcements of a round that are not commands.</summary>
    Normal = 1,

    /// <summary>A coach's command during a round: firm and energetic, never screaming.</summary>
    Energetic = 2,

    /// <summary>Very soft, quiet and slow, like a yoga teacher: the cool-down.</summary>
    Relaxing = 3,
}
