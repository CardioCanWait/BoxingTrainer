namespace Ccw.Sports.BoxingTrainer.Domain.Execution;

/// <summary>Events that move a workout between <see cref="WorkoutExecutionState"/>s.</summary>
public enum ExecutionTrigger
{
    /// <summary>The lead-in ended and the first block starts.</summary>
    Begin = 1,

    /// <summary>The user pauses.</summary>
    Pause = 2,

    /// <summary>The user resumes from a pause.</summary>
    Resume = 3,

    /// <summary>A block ended and its rest starts.</summary>
    StartRest = 4,

    /// <summary>The rest ended and the next block starts.</summary>
    EndRest = 5,

    /// <summary>The last block ended.</summary>
    Finish = 6,

    /// <summary>The workout is cut short.</summary>
    Interrupt = 7,
}
