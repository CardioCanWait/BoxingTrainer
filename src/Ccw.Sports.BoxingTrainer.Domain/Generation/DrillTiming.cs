using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;

namespace Ccw.Sports.BoxingTrainer.Domain.Generation;

/// <summary>
/// Recovery-aware timing rules shared by the drill generators. The spacing between announced techniques starts from a
/// skill-level base (slower for beginners), is scaled by intensity and objective, and is then raised to a floor set by the
/// most demanding technique in the sequence (committed full-rotation techniques need more recovery than quick ones).
/// All results are whole multiples of 100 ms so they survive the millisecond-based plan format. Pure and deterministic.
/// </summary>
public static class DrillTiming
{
    private static readonly TimeSpan CommittedFloor = TimeSpan.FromMilliseconds(1000);
    private static readonly TimeSpan QuickFloor = TimeSpan.FromMilliseconds(600);

    /// <summary>Spacing between announced techniques for <paramref name="techniques"/>.</summary>
    public static TimeSpan CommandInterval(GenerationOptions options, IReadOnlyCollection<TechniqueDefinition> techniques)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(techniques);

        var baseMs = options.Skill switch
        {
            SkillLevel.Beginner => 2500,
            SkillLevel.Intermediate => 1800,
            _ => 1300,
        };

        var intensityPercent = 130 - (6 * options.Intensity);
        var objectivePercent = options.Objective switch
        {
            WorkoutObjective.SpeedAndExplosiveness => 85,
            WorkoutObjective.Technique => 120,
            _ => 100,
        };

        var milliseconds = baseMs * intensityPercent / 100 * objectivePercent / 100;
        var floor = techniques.Any(t => t.Cadence == TechniqueCadence.Committed) ? CommittedFloor : QuickFloor;
        return RoundUp(TimeSpan.FromMilliseconds(Math.Max(milliseconds, floor.TotalMilliseconds)));
    }

    /// <summary>Time one pass through the sequence takes at <paramref name="commandInterval"/>.</summary>
    public static TimeSpan PassDuration(int techniqueCount, TimeSpan commandInterval) => commandInterval * techniqueCount;

    /// <summary>Cadence at which the coach repeats a combination: one pass plus a breathing gap of at least one second.</summary>
    public static TimeSpan RepeatInterval(int techniqueCount, TimeSpan commandInterval) =>
        RoundUp(PassDuration(techniqueCount, commandInterval) + (commandInterval > TimeSpan.FromSeconds(1) ? commandInterval : TimeSpan.FromSeconds(1)));

    /// <summary>Rounds up to the next 100 ms.</summary>
    public static TimeSpan RoundUp(TimeSpan value) =>
        TimeSpan.FromMilliseconds(Math.Ceiling(value.TotalMilliseconds / 100d) * 100d);
}
