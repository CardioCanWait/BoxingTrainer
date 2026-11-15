namespace Ccw.Sports.BoxingTrainer.Domain.UserData;

/// <summary>How a recorded workout session ended.</summary>
public enum WorkoutCompletionStatus
{
    /// <summary>The user went through the whole plan.</summary>
    Completed = 1,

    /// <summary>The user stopped before the plan ended.</summary>
    EndedEarly = 2,
}
