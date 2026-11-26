namespace Ccw.Sports.BoxingTrainer.Domain.Workouts;

/// <summary>
/// Coaching style used to deliver a <see cref="DrillPlan"/>. V1 never counts repetitions: repetition is either
/// time-based and self-paced, or explicitly paced by repeated coach commands.
/// </summary>
public enum DrillExecutionMode
{
    /// <summary>Each movement is announced separately with configurable spacing.</summary>
    IndividualCommands = 1,

    /// <summary>The coach guides the user through one extended sequence.</summary>
    ContinuousSequence = 2,

    /// <summary>The coach repeats a combination at a configured cadence.</summary>
    CoachPacedRepetition = 3,

    /// <summary>The user repeats the combination alone for a given time; the coach stays silent.</summary>
    TimedSelfPacedRepetition = 4,

    /// <summary>Conditioning or effort instruction such as "Straight punches! Fifteen seconds! Go!".</summary>
    Conditioning = 5,

    /// <summary>The coach calls a combination move by move and then leaves a calculated time to perform it; a drill longer than one call repeats it.</summary>
    CalledCombination = 6,
}
