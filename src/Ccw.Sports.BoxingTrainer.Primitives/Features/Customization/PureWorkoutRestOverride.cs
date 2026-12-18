using Ccw.Sports.BoxingTrainer.Domain.Workouts;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Customization;

/// <summary>
/// Applies a user-chosen rest to a planned workout: every main round except the last rests for the given time, the warm-up, cool-down and the final round keep
/// their original rest. Needed because the planner derives the rest from objective, intensity and skill and has no rest input of its own.
/// </summary>
public static class PureWorkoutRestOverride
{
    /// <summary>Returns a copy of <paramref name="plan"/> whose rest between main rounds is <paramref name="rest"/>.</summary>
    public static WorkoutPlan Apply(WorkoutPlan plan, TimeSpan rest)
    {
        ArgumentNullException.ThrowIfNull(plan);
        var rounds = plan.Rounds
            .Select((round, index) => index < plan.Rounds.Length - 1 ? WithRest(round, rest) : round)
            .ToList();
        return new WorkoutPlan(
            plan.Id, plan.Sport, plan.RulesetId, plan.Objective, plan.SkillLevel, plan.TrainingMode, plan.Intensity, rounds,
            plan.WarmUp, plan.CoolDown, plan.TemplateId, plan.GeneratorVersion, plan.RuleSetVersion, plan.RandomSeed, plan.GeneratedAtUtc);
    }

    private static RoundPlan WithRest(RoundPlan round, TimeSpan rest) =>
        new(round.Id, round.Focus, round.Duration, round.Drills, round.RelativeDifficulty, rest, round.Intervals);
}
