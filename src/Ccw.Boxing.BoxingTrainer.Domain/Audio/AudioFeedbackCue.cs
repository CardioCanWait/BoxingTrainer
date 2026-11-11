namespace Ccw.Boxing.BoxingTrainer.Domain.Audio;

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
}
