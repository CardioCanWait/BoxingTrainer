using System.Globalization;
using System.Text;
using Ccw.Boxing.BoxingTrainer.Domain.Workouts;

namespace Ccw.Boxing.BoxingTrainer.Primitives.Features.Execution;

/// <summary>How the current pace compares with the nominal pace of the workout.</summary>
public enum PaceTone
{
    /// <summary>Slower than planned.</summary>
    Slower = 1,

    /// <summary>The planned pace.</summary>
    Nominal = 2,

    /// <summary>Faster than planned.</summary>
    Faster = 3,
}

/// <summary>
/// Deterministic formatting for the active workout screen: countdown clock text, the "round n of m" position, the technique combination of a drill and the pace
/// classification. Pure and culture independent (digits only, no words), so the screen decides every translatable word and these functions stay trivially
/// testable.
/// </summary>
public static class PureActiveWorkoutDisplay
{
    /// <summary>Formats a time as minutes and seconds ("3:05"), rounding a partial second up so a countdown never shows 0:00 before it ends; negative values show 0:00.</summary>
    public static string FormatClock(TimeSpan time)
    {
        var seconds = time <= TimeSpan.Zero ? 0 : (long)Math.Ceiling(time.TotalSeconds);
        return string.Create(CultureInfo.InvariantCulture, $"{seconds / 60}:{seconds % 60:00}");
    }

    /// <summary>The time left in a segment; never negative.</summary>
    public static TimeSpan Remaining(TimeSpan elapsed, TimeSpan duration)
    {
        var left = duration - elapsed;
        return left < TimeSpan.Zero ? TimeSpan.Zero : left;
    }

    /// <summary>How far a segment has run, from 0 (not started) to 1 (finished); 0 for a segment without a positive duration.</summary>
    public static double Progress(TimeSpan elapsed, TimeSpan duration)
    {
        if (duration <= TimeSpan.Zero)
        {
            return 0;
        }

        return Math.Clamp(elapsed / duration, 0, 1);
    }

    /// <summary>
    /// Finds which main round a block is: <paramref name="number"/> is one-based and <paramref name="total"/> the number of main rounds. False for the warm-up and
    /// the cooldown (and for a block index outside the workout), which are not counted as rounds.
    /// </summary>
    public static bool TryGetRound(WorkoutPlan plan, int blockIndex, out int number, out int total)
    {
        ArgumentNullException.ThrowIfNull(plan);
        var offset = plan.WarmUp is null ? 0 : 1;
        total = plan.Rounds.Length;
        number = blockIndex - offset + 1;
        return number >= 1 && number <= total;
    }

    /// <summary>Turns a technique key such as "rear-low-kick" into readable words ("Rear low kick").</summary>
    public static string TechniqueLabel(string techniqueId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(techniqueId);
        var words = techniqueId.Trim().Replace('-', ' ').Replace('_', ' ');
        var builder = new StringBuilder(words.Length);
        for (var i = 0; i < words.Length; i++)
        {
            builder.Append(i == 0 ? char.ToUpper(words[i], CultureInfo.InvariantCulture) : words[i]);
        }

        return builder.ToString();
    }

    /// <summary>The combination of a drill as one line, for example "Jab – Cross – Rear low kick".</summary>
    public static string ComboText(DrillPlan drill)
    {
        ArgumentNullException.ThrowIfNull(drill);
        return string.Join(" – ", drill.Techniques.Select(t => TechniqueLabel(t.TechniqueId)));
    }

    /// <summary>The pace as a percentage of the planned pace, for example "125%".</summary>
    public static string PaceText(int pacePercent) => string.Create(CultureInfo.InvariantCulture, $"{pacePercent}%");

    /// <summary>Classifies a pace against <see cref="PurePaceLadder.NominalPercent"/>.</summary>
    public static PaceTone ToneOf(int pacePercent) =>
        pacePercent < PurePaceLadder.NominalPercent ? PaceTone.Slower : pacePercent > PurePaceLadder.NominalPercent ? PaceTone.Faster : PaceTone.Nominal;
}
