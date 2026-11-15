namespace Ccw.Sports.BoxingTrainer.Domain.Audio;

/// <summary>Closed set of Feedback phrases in the semantic audio vocabulary; each value maps to exactly one fragment key in the Primitives vocabulary module.</summary>
public enum AudioFeedbackCue
{
    /// <summary>Spoken as "Good!".</summary>
    Good = 1,

    /// <summary>Spoken as "Keep going!".</summary>
    KeepGoing = 2,

    /// <summary>Spoken as "Stay sharp!".</summary>
    StaySharp = 3,

    /// <summary>Spoken as "Well done!".</summary>
    WellDone = 4,

    /// <summary>Spoken as "Okay, slowing down!" right after the user pressed Slower.</summary>
    SlowingDown = 5,

    /// <summary>Spoken as "Speeding up!" right after the user pressed Faster.</summary>
    SpeedingUp = 6,
}
