using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;

namespace Ccw.Sports.BoxingTrainer.Domain.Generation;

/// <summary>
/// Timing estimates for a called combination. The time to perform starts after the last strike and is made of recalling the combination (a base plus a bit per
/// move), throwing every move out and back to guard (slower for lower skill levels) and a reset that gets shorter with intensity; a repeat of a combination
/// the athlete already knows needs only a short recall. Planned speech assumes 400 ms per strike and no added pause between strikes. The called round generator
/// uses these estimates to build drills. All results are whole multiples of 100 ms. Pure and deterministic. The values are coaching estimates, not measurements;
/// perform time is a reference timing that the normal workout pace scales by <see cref="NominalSpeedUp"/> through <see cref="AtNominalPace"/>.
/// </summary>
public static class CallTiming
{
    private const double MemorisedRecallMs = 200;
    private const double PlannedSpeechPerMoveMs = 400;

    /// <summary>How many times faster than the reference timings the normal pace is (the owner's choice after listening on a phone).</summary>
    public const double NominalSpeedUp = 2.86;

    /// <summary>What a reference pause or time to perform lasts at the normal pace, in whole milliseconds.</summary>
    public static TimeSpan AtNominalPace(TimeSpan reference) =>
        TimeSpan.FromMilliseconds(Math.Round(reference.TotalMilliseconds / NominalSpeedUp, MidpointRounding.AwayFromZero));

    /// <summary>Legacy spacing stored in <see cref="DrillPlan.CommandInterval"/> for saved-plan compatibility; playback does not insert it between strikes.</summary>
    public static TimeSpan MovePause(SkillLevel skill) => TimeSpan.FromMilliseconds(skill switch
    {
        SkillLevel.Beginner => 450,
        SkillLevel.Intermediate => 250,
        _ => 120,
    });

    /// <summary>
    /// Speech length assumed while planning: 0.4 s per move with no added inter-strike pause, rounded to 100 ms. It is deliberately shorter than real voice
    /// clips so that a planned round holds spare calls; the engine starts only those that can still be finished.
    /// </summary>
    public static TimeSpan PlannedSpeech(int moves)
    {
        Guard.InRange(moves, 1, int.MaxValue, nameof(moves));
        var milliseconds = PlannedSpeechPerMoveMs * moves;
        return TimeSpan.FromMilliseconds(Math.Round(milliseconds / 100d, MidpointRounding.AwayFromZero) * 100d);
    }

    /// <summary>Time the athlete gets, after the last spoken move, to perform the combination.</summary>
    /// <param name="techniques">The combination.</param>
    /// <param name="skill">Skill level of the athlete.</param>
    /// <param name="intensity">Workout intensity from 1 to 10; 5 leaves the reset unchanged.</param>
    /// <param name="memorised">True for a repeat of a combination that was just called.</param>
    public static TimeSpan Perform(IReadOnlyList<TechniqueDefinition> techniques, SkillLevel skill, int intensity, bool memorised)
    {
        ArgumentNullException.ThrowIfNull(techniques);
        Guard.InRange(intensity, RoundPlan.MinDifficulty, RoundPlan.MaxDifficulty, nameof(intensity));
        var (recall, recallPerMove, reset) = skill switch
        {
            SkillLevel.Beginner => (600d, 150d, 800d),
            SkillLevel.Intermediate => (400d, 100d, 600d),
            _ => (300d, 50d, 400d),
        };

        var recalled = memorised ? MemorisedRecallMs : recall + (recallPerMove * techniques.Count);
        var moves = StrikePerformance(techniques, skill).TotalMilliseconds;
        var milliseconds = Math.Round(recalled + moves + (reset * (130 - (6 * intensity)) / 100d), MidpointRounding.AwayFromZero);
        return TimeSpan.FromMilliseconds(Math.Ceiling(milliseconds / 100d) * 100d);
    }

    /// <summary>The sum of the time to throw each technique and return to guard, scaled for the athlete's skill level, without recall or reset time.</summary>
    public static TimeSpan StrikePerformance(IReadOnlyList<TechniqueDefinition> techniques, SkillLevel skill)
    {
        ArgumentNullException.ThrowIfNull(techniques);
        var scale = skill switch
        {
            SkillLevel.Beginner => 1.5,
            SkillLevel.Intermediate => 1.15,
            _ => 0.95,
        };
        return TimeSpan.FromMilliseconds(techniques.Sum(MoveMilliseconds) * scale);
    }

    /// <summary>Time one move takes at the reference level, from the guard and back to it.</summary>
    private static double MoveMilliseconds(TechniqueDefinition technique) => technique.Category switch
    {
        TechniqueCategory.Punch when technique.TargetLevel == TargetLevel.Middle => 900,
        TechniqueCategory.Punch => technique.Id switch { "jab" => 600, "cross" => 750, "lead-back-fist" or "rear-back-fist" => 1100, _ => 850 },
        TechniqueCategory.Kick when technique.Id is "switch-kick" or "lead-back-kick" or "rear-back-kick" => 1900,
        TechniqueCategory.Kick => technique.IsFrontKick ? 1200 : 1500,
        TechniqueCategory.Knee => 1200,
        TechniqueCategory.Elbow => 900,
        _ => 800,
    };
}
