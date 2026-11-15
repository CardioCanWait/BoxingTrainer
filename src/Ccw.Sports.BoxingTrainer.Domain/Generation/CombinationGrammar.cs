using System.Collections.Immutable;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using static Ccw.Sports.BoxingTrainer.Domain.Generation.CombinationSlot;

namespace Ccw.Sports.BoxingTrainer.Domain.Generation;

/// <summary>
/// The built-in set of <see cref="CombinationPattern"/> templates plus the length rules that scale combination size with
/// skill level and objective. Patterns encode coaching structure (attack chains, attack-defend-counter, entries and
/// exits with footwork, punch-to-kick transfers) and deliberately contain no technique ids.
/// </summary>
public static class CombinationGrammar
{
    private static readonly WorkoutObjective[] Defensive =
        [WorkoutObjective.Technique, WorkoutObjective.Coordination, WorkoutObjective.FightOriented, WorkoutObjective.MixedConditioning];

    private static readonly WorkoutObjective[] Offensive =
        [WorkoutObjective.SpeedAndExplosiveness, WorkoutObjective.Power, WorkoutObjective.HighIntensityConditioning, WorkoutObjective.AerobicConditioning];

    /// <summary>All patterns in a fixed order.</summary>
    public static ImmutableArray<CombinationPattern> Patterns { get; } =
    [
        new("punch-chain", SkillLevel.Beginner, Offensive, [new(Punch, 2, 5)]),
        new("punch-then-power", SkillLevel.Beginner, Offensive, [new(Punch, 1, 3), new(Strike, 1, 1)]),
        new("punch-to-leg", SkillLevel.Beginner, [WorkoutObjective.Power, WorkoutObjective.FightOriented], [new(Punch, 1, 3), new(LegStrike, 1, 2)]),
        new("leg-to-punch", SkillLevel.Beginner, [WorkoutObjective.Coordination, WorkoutObjective.FightOriented], [new(LegStrike, 1, 1), new(Punch, 1, 3)]),
        new("mixed-strikes", SkillLevel.Intermediate, [WorkoutObjective.FightOriented, WorkoutObjective.Coordination], [new(Strike, 3, 6)]),
        new("attack-defend-counter", SkillLevel.Intermediate, Defensive, [new(Strike, 1, 3), new(Defense, 1, 1), new(Strike, 1, 3)]),
        new("defend-counter", SkillLevel.Intermediate, Defensive, [new(Defense, 1, 1), new(Strike, 2, 4)]),
        new("entry-attack", SkillLevel.Beginner, [WorkoutObjective.Technique, WorkoutObjective.Coordination], [new(Footwork, 1, 1), new(Strike, 2, 4)]),
        new("attack-exit", SkillLevel.Beginner, [WorkoutObjective.Technique, WorkoutObjective.FightOriented], [new(Strike, 2, 4), new(Footwork, 1, 1)]),
        new("double-defence", SkillLevel.Advanced, [WorkoutObjective.Coordination, WorkoutObjective.FightOriented], [new(Strike, 1, 2), new(Defense, 1, 1), new(Strike, 1, 2), new(Defense, 1, 1), new(Strike, 1, 2)]),
        new("elbow-finish", SkillLevel.Advanced, [WorkoutObjective.FightOriented, WorkoutObjective.Power], [new(Punch, 1, 3), new(Elbow, 1, 1)]),
    ];

    /// <summary>Smallest and largest combination length suited to the skill level and objective of <paramref name="options"/>.</summary>
    public static (int Min, int Max) LengthRange(GenerationOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        var (min, max) = options.Skill switch
        {
            SkillLevel.Beginner => (2, 4),
            SkillLevel.Intermediate => (3, 5),
            _ => (4, 7),
        };

        switch (options.Objective)
        {
            case WorkoutObjective.Coordination or WorkoutObjective.FightOriented:
                max++;
                break;
            case WorkoutObjective.Power:
                max = Math.Max(min, max - 1);
                break;
        }

        return (min, max);
    }
}
