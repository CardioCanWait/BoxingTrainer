namespace Ccw.Sports.BoxingTrainer.Domain.Audio;

/// <summary>Closed set of Transition phrases in the semantic audio vocabulary; each value maps to exactly one fragment key in the Primitives vocabulary module.</summary>
public enum AudioTransitionCue
{
    /// <summary>Spoken as "Get ready".</summary>
    GetReady = 1,

    /// <summary>Spoken as a round-start phrase such as "Starting the round".</summary>
    RoundStart = 2,

    /// <summary>Spoken as "Time! Stop".</summary>
    RoundEnd = 3,

    /// <summary>Spoken as "Rest".</summary>
    RestStart = 4,

    /// <summary>Spoken as "Ten seconds left".</summary>
    TenSecondsLeft = 5,

    /// <summary>Spoken as "Last round".</summary>
    LastRound = 6,

    /// <summary>Spoken as "Workout complete".</summary>
    WorkoutComplete = 7,
}
