using Ccw.Sports.BoxingTrainer.Domain.Workouts;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Workouts;

/// <summary>Deterministic numbers shown on workout cards (minutes and round counts) so views and view models never compute them.</summary>
public static class PureWorkoutSummary
{
    /// <summary>Total workout length in whole minutes, at least 1.</summary>
    public static int Minutes(WorkoutPlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        return Minutes(plan.TotalDuration);
    }

    /// <summary>A duration in whole minutes, rounded to nearest and at least 1.</summary>
    public static int Minutes(TimeSpan duration) => Math.Max(1, (int)Math.Round(duration.TotalMinutes, MidpointRounding.AwayFromZero));

    /// <summary>The length in seconds rounded to one decimal place (halves round away from zero), never negative.</summary>
    public static double Seconds(TimeSpan duration) =>
        Math.Round(Math.Max(0, duration.TotalSeconds), 1, MidpointRounding.AwayFromZero);
}
