namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Privacy;

/// <summary>
/// Decides when a run of taps on the About page has reached the count that reveals the developer console, the same way Android
/// reveals its developer options. It only counts: the About view model keeps the running total per visit and never stores it, so
/// the console is hidden again the next time the page opens and needs the full run of taps once more.
/// </summary>
public static class PureSecretTapGate
{
    /// <summary>Number of taps on the About page that reveals the developer console.</summary>
    public const int RequiredTaps = 8;

    /// <summary>
    /// Counts one more tap on top of <paramref name="tapsSoFar"/>; <paramref name="unlocked"/> is true once <see cref="RequiredTaps"/> is reached.
    /// Counting stops at the required number so further taps keep the console revealed without overflowing.
    /// </summary>
    public static int Register(int tapsSoFar, out bool unlocked)
    {
        var taps = Math.Min(Math.Max(tapsSoFar, 0) + 1, RequiredTaps);
        unlocked = taps >= RequiredTaps;
        return taps;
    }
}
