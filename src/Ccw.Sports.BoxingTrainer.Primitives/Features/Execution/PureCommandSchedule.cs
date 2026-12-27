using Ccw.Sports.BoxingTrainer.Domain.Generation;
using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Execution;

/// <summary>
/// Timing arithmetic for spoken commands inside a drill, all on one elapsed-time axis. A planned interval is the gap
/// from the start of one command to the start of the next; the normal pace shortens it (<see cref="CallTiming.AtNominalPace"/>) and the user's pace scales that
/// (200 percent halves it, 50 percent doubles it). A command that is still being spoken is never cut short, so the next command can never be due before the previous
/// one has ended. Because the next due time is always derived from the last command's start, applying a new pace while
/// the current command is still speaking, or while the engine waits for the next one, re-times every later command
/// without touching the drill or round end, which stay fixed by the plan. However slow the pace, the silence after speech is never longer than
/// <see cref="LongestSilence"/>, so the athlete is not left waiting without knowing what to do. A call of the power focus may stay silent up to
/// <see cref="LongestPowerSilence"/>, because a strike thrown at full power needs time to recover from.
/// </summary>
public static class PureCommandSchedule
{
    /// <summary>The longest the coach stays silent after saying a command.</summary>
    public static readonly TimeSpan LongestSilence = TimeSpan.FromSeconds(3);

    /// <summary>The longest the coach stays silent after calling a combination of the power focus.</summary>
    public static readonly TimeSpan LongestPowerSilence = TimeSpan.FromSeconds(6);

    /// <summary>The longest performance interval for a complete combination.</summary>
    public static readonly TimeSpan LongestCombinationSilence = TimeSpan.FromSeconds(6);

    /// <summary>Calculates the scaled time to throw each announced technique, with the shared timing multiplier and workout pace.</summary>
    public static TimeSpan CombinationPerformWait(IReadOnlyList<TechniqueDefinition> techniques, SkillLevel skill, int multiplierPercent,
        int pacePercent, WorkoutObjective focus = WorkoutObjective.Technique)
    {
        ArgumentNullException.ThrowIfNull(techniques);
        ArgumentOutOfRangeException.ThrowIfLessThan(multiplierPercent, PerformanceTimeMultiplier.MinimumPercent);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(multiplierPercent, PerformanceTimeMultiplier.MaximumPercent);
        var strikePerformance = CallTiming.StrikePerformance(techniques, skill);
        var adjusted = TimeSpan.FromMilliseconds(strikePerformance.TotalMilliseconds * multiplierPercent / 100d);
        return CombinationPerformWait(adjusted, pacePercent, focus);
    }

    /// <summary>Scales a legacy fallback combination interval with the combination safety cap.</summary>
    public static TimeSpan CombinationPerformWait(TimeSpan plannedPerformance, int pacePercent, WorkoutObjective focus = WorkoutObjective.Technique)
    {
        var scaled = ScaledInterval(plannedPerformance, pacePercent);
        var longest = focus == WorkoutObjective.SpeedAndPower ? LongestPowerSilence : LongestCombinationSilence;
        return scaled < longest ? scaled : longest;
    }

    /// <summary>
    /// The silence left to perform what was just called: the planned time scaled by pace, at most <see cref="LongestSilence"/>, or
    /// <see cref="LongestPowerSilence"/> when the drill has the power focus.
    /// </summary>
    public static TimeSpan PerformWait(TimeSpan perform, int pacePercent, WorkoutObjective focus = WorkoutObjective.Technique)
    {
        var scaled = ScaledInterval(perform, pacePercent);
        var longest = focus == WorkoutObjective.SpeedAndPower ? LongestPowerSilence : LongestSilence;
        return scaled < longest ? scaled : longest;
    }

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

    /// <summary>
    /// When the command after the last one is due: the last start plus the scaled interval, but not before the last command ended and at most
    /// <see cref="LongestSilence"/> after that.
    /// </summary>
    public static TimeSpan NextDue(TimeSpan lastStart, TimeSpan lastEnd, TimeSpan plannedInterval, int pacePercent)
    {
        if (lastEnd < lastStart)
        {
            throw new ArgumentException("A command cannot end before it starts.", nameof(lastEnd));
        }

        var due = lastStart + ScaledInterval(plannedInterval, pacePercent);
        var latest = lastEnd + LongestSilence;
        return due < lastEnd ? lastEnd : due > latest ? latest : due;
    }

    /// <summary>True when a command due at <paramref name="due"/> still starts inside the segment that ends at <paramref name="segmentEnd"/>.</summary>
    public static bool StartsBefore(TimeSpan due, TimeSpan segmentEnd) => due < segmentEnd;
}
