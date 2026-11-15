namespace Ccw.Sports.BoxingTrainer.Domain.Workouts;

/// <summary>
/// Repeating work/rest structure of a round: <see cref="Repetitions"/> work periods separated by rest periods.
/// Rest occurs only between work periods, so <see cref="TotalDuration"/> is
/// <c>Repetitions * WorkDuration + (Repetitions - 1) * RestDuration</c>. The ratio is data only; the schedule makes no
/// claim about the physiological adaptation it develops.
/// </summary>
public sealed record IntervalSchedule
{
    /// <summary>Creates a validated schedule.</summary>
    public IntervalSchedule(TimeSpan workDuration, TimeSpan restDuration, int repetitions)
    {
        WorkDuration = Guard.Positive(workDuration, nameof(workDuration));
        RestDuration = Guard.NotNegative(restDuration, nameof(restDuration));
        Repetitions = Guard.InRange(repetitions, 1, 1000, nameof(repetitions));
    }

    /// <summary>Length of each work period.</summary>
    public TimeSpan WorkDuration { get; }

    /// <summary>Length of each rest period between work periods (may be zero).</summary>
    public TimeSpan RestDuration { get; }

    /// <summary>Number of work periods (at least one).</summary>
    public int Repetitions { get; }

    /// <summary>Total length including the rests between work periods.</summary>
    public TimeSpan TotalDuration => (WorkDuration * Repetitions) + (RestDuration * (Repetitions - 1));
}
