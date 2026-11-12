using Ccw.Boxing.BoxingTrainer.Domain.Workouts;

namespace Ccw.Boxing.BoxingTrainer.Domain.Planning;

/// <summary>
/// Chooses the rest after a training round. The base rest follows the round objective (short for aerobic work, longer for explosive speed and power
/// efforts, one minute for fight-oriented rounds as in competition), then scales with intensity and skill: harder workouts and beginners rest longer,
/// advanced athletes slightly shorter. Values are rounded to 5 seconds and clamped to 20 s .. 3 min. The numbers are scheduling data, not a claim that
/// a rest "develops" a particular physiological capacity. Pure and deterministic.
/// </summary>
public static class RestSchedulePolicy
{
    /// <summary>Rest used between adjacent warm-up, training and cooldown blocks when no objective-specific rest applies.</summary>
    public static readonly TimeSpan TransitionRest = TimeSpan.FromSeconds(20);

    private static readonly TimeSpan MinRest = TimeSpan.FromSeconds(20);
    private static readonly TimeSpan MaxRestBetweenRounds = TimeSpan.FromMinutes(3);

    /// <summary>Rest after a training round that is followed by another block.</summary>
    /// <param name="objective">Objective of the round that just finished.</param>
    /// <param name="intensity">Workout intensity, 1 to 10.</param>
    /// <param name="skill">Practitioner skill level.</param>
    public static TimeSpan RestAfterRound(WorkoutObjective objective, int intensity, SkillLevel skill)
    {
        Guard.Defined(objective, nameof(objective));
        Guard.Defined(skill, nameof(skill));
        Guard.InRange(intensity, RoundPlan.MinDifficulty, RoundPlan.MaxDifficulty, nameof(intensity));

        var baseSeconds = objective switch
        {
            WorkoutObjective.AerobicConditioning => 30,
            WorkoutObjective.Technique => 45,
            WorkoutObjective.Coordination => 45,
            WorkoutObjective.MixedConditioning => 45,
            WorkoutObjective.FightOriented => 60,
            WorkoutObjective.HighIntensityConditioning => 60,
            WorkoutObjective.SpeedAndExplosiveness => 75,
            _ => 90,
        };

        var intensityPercent = 90 + (3 * intensity);
        var skillPercent = skill switch
        {
            SkillLevel.Beginner => 125,
            SkillLevel.Intermediate => 100,
            _ => 90,
        };

        var seconds = baseSeconds * intensityPercent / 100d * skillPercent / 100d;
        var rounded = TimeSpan.FromSeconds(Math.Round(seconds / 5d) * 5d);
        return rounded < MinRest ? MinRest : rounded > MaxRestBetweenRounds ? MaxRestBetweenRounds : rounded;
    }
}
