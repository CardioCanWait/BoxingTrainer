using Ccw.Sports.BoxingTrainer.Domain.Workouts;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Workouts;

/// <summary>
/// Leaves out the warm-up and cool-down the user does not want. A shortened plan gets a marked id, so a checkpoint saved for one shape of a workout is never
/// resumed on another (the block positions differ); <see cref="SourceId"/> gives back the id of the workout itself, which is what the training history records.
/// Applied when a workout is started. Pure and deterministic.
/// </summary>
public static class PureOptionalBlocks
{
    private const char Marker = '~';

    /// <summary>The plan with only the wanted optional blocks; the same instance when nothing is left out.</summary>
    public static WorkoutPlan Apply(WorkoutPlan plan, bool includeWarmUp, bool includeCoolDown)
    {
        ArgumentNullException.ThrowIfNull(plan);
        var dropWarmUp = !includeWarmUp && plan.WarmUp is not null;
        var dropCoolDown = !includeCoolDown && plan.CoolDown is not null;
        if (!dropWarmUp && !dropCoolDown)
        {
            return plan;
        }

        var id = plan.Id + (dropWarmUp ? $"{Marker}no-warm-up" : string.Empty) + (dropCoolDown ? $"{Marker}no-cool-down" : string.Empty);
        return new WorkoutPlan(
            id, plan.Sport, plan.RulesetId, plan.Objective, plan.SkillLevel, plan.TrainingMode, plan.Intensity, plan.Rounds,
            dropWarmUp ? null : plan.WarmUp, dropCoolDown ? null : plan.CoolDown, plan.TemplateId, plan.GeneratorVersion, plan.RuleSetVersion, plan.RandomSeed);
    }

    /// <summary>The id of the workout a started plan came from.</summary>
    public static string SourceId(string planId)
    {
        ArgumentNullException.ThrowIfNull(planId);
        var marked = planId.IndexOf($"{Marker}no-", StringComparison.Ordinal);
        return marked > 0 ? planId[..marked] : planId;
    }
}
