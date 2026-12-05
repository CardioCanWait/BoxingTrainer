using Ccw.Sports.BoxingTrainer.Domain.Generation;
using Ccw.Sports.BoxingTrainer.Domain.UserData;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Execution;

/// <summary>
/// Timing arithmetic for spoken commands inside a drill, all on one elapsed-time axis. A planned interval is the gap
/// from the start of one command to the start of the next; the normal pace shortens it (<see cref="CallTiming.AtNominalPace"/>) and the user's pace scales that
/// (200 percent halves it, 50 percent doubles it). A command that is still being spoken is never cut short, so the next command can never be due before the previous
/// one has ended. Because the next due time is always derived from the last command's start, applying a new pace while
/// the current command is still speaking, or while the engine waits for the next one, re-times every later command
/// without touching the drill or round end, which stay fixed by the plan.
/// </summary>
public static class PureCommandSchedule
{
    /// <summary>The planned interval scaled by pace, rounded to whole milliseconds; a planned interval never scales to nothing, however fast the pace.</summary>
    public static TimeSpan ScaledInterval(TimeSpan plannedInterval, int pacePercent)
    {
        if (plannedInterval < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(plannedInterval), plannedInterval, "Interval must not be negative.");
        }

        if (pacePercent < PaceAdjustment.MinPacePercent)
        {
            throw new ArgumentOutOfRangeException(nameof(pacePercent), pacePercent, "Pace is outside the accepted range.");
        }

        var milliseconds = plannedInterval.TotalMilliseconds * PurePaceLadder.NominalPercent / (CallTiming.NominalSpeedUp * pacePercent);
        var rounded = Math.Round(milliseconds, MidpointRounding.AwayFromZero);
        return TimeSpan.FromMilliseconds(plannedInterval > TimeSpan.Zero ? Math.Max(rounded, 1) : rounded);
    }

    /// <summary>When the command after the last one is due: the last start plus the scaled interval, but not before the last command ended.</summary>
    public static TimeSpan NextDue(TimeSpan lastStart, TimeSpan lastEnd, TimeSpan plannedInterval, int pacePercent)
    {
        if (lastEnd < lastStart)
        {
            throw new ArgumentException("A command cannot end before it starts.", nameof(lastEnd));
        }

        var due = lastStart + ScaledInterval(plannedInterval, pacePercent);
        return due < lastEnd ? lastEnd : due;
    }

    /// <summary>True when a command due at <paramref name="due"/> still starts inside the segment that ends at <paramref name="segmentEnd"/>.</summary>
    public static bool StartsBefore(TimeSpan due, TimeSpan segmentEnd) => due < segmentEnd;
}
