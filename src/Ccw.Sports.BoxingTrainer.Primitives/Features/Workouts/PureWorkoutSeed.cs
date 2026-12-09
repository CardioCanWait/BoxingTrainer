namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Workouts;

/// <summary>Derives stable workout-planning seeds from UTC calendar days for catalog and custom workout planning.</summary>
public static class PureWorkoutSeed
{
    /// <summary>Returns the number of whole UTC days since the Unix epoch.</summary>
    public static int SeedForDay(DateTimeOffset now) => (int)(now.UtcDateTime.Date - DateTime.UnixEpoch).TotalDays;
}
