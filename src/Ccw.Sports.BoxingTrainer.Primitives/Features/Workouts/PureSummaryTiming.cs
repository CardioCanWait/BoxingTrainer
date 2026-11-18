namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Workouts;

/// <summary>
/// Deterministic number shaping for the written workout summary, so presentation code never rounds or converts durations itself: short cadences such as the
/// spacing between announced techniques are shown in seconds with at most one decimal ("4" or "2.5"). Pure; formatting into the user's language stays in the UI layer.
/// </summary>
public static class PureSummaryTiming
{
    /// <summary>The length in seconds rounded to one decimal place (halves round away from zero), never negative.</summary>
    public static double Seconds(TimeSpan duration) =>
        Math.Round(Math.Max(0, duration.TotalSeconds), 1, MidpointRounding.AwayFromZero);
}
