namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Notifications;

/// <summary>
/// Prevents repeated foreground notification runs when a user quickly switches back to the app.
/// The MAUI lifecycle service uses this deterministic rule before asking the application service to evaluate rules.
/// </summary>
public static class PureNotificationForegroundThrottle
{
    /// <summary>Minimum time between foreground runs.</summary>
    public static readonly TimeSpan MinimumInterval = TimeSpan.FromMinutes(5);

    /// <summary>Returns whether a foreground run may start at the supplied time.</summary>
    public static bool ShouldRun(DateTimeOffset? lastRunUtc, DateTimeOffset nowUtc) =>
        lastRunUtc is null || nowUtc < lastRunUtc || nowUtc - lastRunUtc >= MinimumInterval;
}
