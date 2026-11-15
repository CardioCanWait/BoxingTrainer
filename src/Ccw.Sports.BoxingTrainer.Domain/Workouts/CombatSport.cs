namespace Ccw.Sports.BoxingTrainer.Domain.Workouts;

/// <summary>
/// Combat sport a workout is built for. The workout engine stays sport-agnostic; the sport only selects which
/// ruleset (see <see cref="WorkoutPlan.RulesetId"/>) constrains technique selection upstream of the plan.
/// </summary>
public enum CombatSport
{
    /// <summary>Boxing: punches, defence, limited movement.</summary>
    Boxing = 1,

    /// <summary>Kickboxing: boxing plus kicks; permitted techniques depend on the ruleset (e.g. K-1).</summary>
    Kickboxing = 2,

    /// <summary>Muay Thai: punches, kicks, teeps, knees and elbows.</summary>
    MuayThai = 3,
}
