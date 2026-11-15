namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Workouts;

/// <summary>Reason a workout-plan JSON document could not be read.</summary>
public enum WorkoutPlanJsonError
{
    /// <summary>The text is not valid JSON or does not match the document shape.</summary>
    Malformed = 1,

    /// <summary>The document has no <c>schemaVersion</c>.</summary>
    MissingSchemaVersion = 2,

    /// <summary>The <c>schemaVersion</c> is not supported by this build.</summary>
    UnsupportedSchemaVersion = 3,

    /// <summary>The document is well-formed but its content violates the workout-plan invariants or uses unknown values.</summary>
    InvalidContent = 4,
}

/// <summary>
/// Raised by <see cref="PureWorkoutPlanJson"/> when a document cannot be turned into a workout plan. Callers
/// (import, cached workout loading) catch this single type and use <see cref="Error"/> to decide how to react,
/// for example offering an app update for <see cref="WorkoutPlanJsonError.UnsupportedSchemaVersion"/>.
/// </summary>
public sealed class WorkoutPlanJsonException : Exception
{
    /// <summary>Creates the exception.</summary>
    public WorkoutPlanJsonException(WorkoutPlanJsonError error, string message, Exception? innerException = null)
        : base(message, innerException)
    {
        Error = error;
    }

    /// <summary>Machine-readable reason.</summary>
    public WorkoutPlanJsonError Error { get; }
}
