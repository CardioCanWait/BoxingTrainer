using Ccw.Sports.BoxingTrainer.Domain.Workouts;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Workouts;

/// <summary>
/// Leaves out the warm-up and cool-down the user does not want. A shortened plan gets a marked id, so a checkpoint saved for one shape of a workout is never
/// resumed on another (the block positions differ); <see cref="SourceId"/> gives back the id of the workout itself, which is what the training history records.
/// Applied when a workout is started. Pure and deterministic.
/// </summary>
public static class PureOptionalBlocks
{
    // The unit separator is a control character: no workout id written by a generator, a catalog or a user contains it, so a marked id cannot be mistaken
    // for another workout's own id.
    private const string NoWarmUp = "\u001fno-warm-up";
    private const string NoCoolDown = "\u001fno-cool-down";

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

        var id = plan.Id + (dropWarmUp ? NoWarmUp : string.Empty) + (dropCoolDown ? NoCoolDown : string.Empty);
        return new WorkoutPlan(
            id, plan.Sport, plan.RulesetId, plan.Objective, plan.SkillLevel, plan.TrainingMode, plan.Intensity, plan.Rounds,
            dropWarmUp ? null : plan.WarmUp, dropCoolDown ? null : plan.CoolDown, plan.TemplateId, plan.GeneratorVersion, plan.RuleSetVersion, plan.RandomSeed, plan.GeneratedAtUtc);
    }

    private static string Without(string id, string suffix) => id.EndsWith(suffix, StringComparison.Ordinal) ? id[..^suffix.Length] : id;

    /// <summary>The id of the workout a started plan came from.</summary>
    public static string SourceId(string planId)
    {
        ArgumentNullException.ThrowIfNull(planId);
        var source = PureCalmBlocks.Unmarked(Without(Without(planId, NoCoolDown), NoWarmUp));
        return source.Length > 0 ? source : planId;
    }
}
