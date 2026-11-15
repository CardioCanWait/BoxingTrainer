namespace Ccw.Sports.BoxingTrainer.Domain.Execution;

/// <summary>
/// Lifecycle state of a running workout. <see cref="Preparing"/> is the get-ready lead-in, <see cref="Active"/> a work
/// block (warm-up, round or cooldown), <see cref="Resting"/> the rest after a block, <see cref="Paused"/> a user pause
/// of any of those, and <see cref="Completed"/> / <see cref="Interrupted"/> the two terminal states. Legal moves between
/// them are defined by the pure state machine in Primitives; this enum only names the states.
/// </summary>
public enum WorkoutExecutionState
{
    /// <summary>Get-ready lead-in before the first block starts.</summary>
    Preparing = 1,

    /// <summary>A work block is running.</summary>
    Active = 2,

    /// <summary>The user paused; the training clock is stopped.</summary>
    Paused = 3,

    /// <summary>Rest between blocks.</summary>
    Resting = 4,

    /// <summary>The whole plan was run to its end. Terminal.</summary>
    Completed = 5,

    /// <summary>The workout ended before its end (confirmed stop or failure). Terminal.</summary>
    Interrupted = 6,
}
