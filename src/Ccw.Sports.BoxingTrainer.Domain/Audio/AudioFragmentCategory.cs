namespace Ccw.Sports.BoxingTrainer.Domain.Audio;

/// <summary>
/// Kind of spoken fragment in the semantic audio vocabulary. The category is the first segment of an
/// <see cref="AudioFragmentKey"/> and lets voice-pack tooling group and review recordings.
/// </summary>
public enum AudioFragmentCategory
{
    /// <summary>A technique name such as "Jab" or "Rear low kick".</summary>
    Technique = 1,

    /// <summary>A short coaching instruction such as "Hands up!".</summary>
    Instruction = 2,

    /// <summary>A complete spoken duration phrase such as "Thirty seconds!", never composed from digits.</summary>
    Duration = 3,

    /// <summary>A structural cue such as "Starting the round" or "Rest".</summary>
    Transition = 4,

    /// <summary>Encouragement or correction feedback such as "Good!".</summary>
    Feedback = 5,
}
