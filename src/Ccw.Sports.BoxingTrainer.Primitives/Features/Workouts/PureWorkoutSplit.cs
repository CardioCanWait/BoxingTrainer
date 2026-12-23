using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Execution;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Workouts;

/// <summary>
/// Splits a workout's displayed duration (<see cref="WorkoutPlan.TotalDuration"/>) into warm-up, workout and cool-down time. Each of the optional blocks takes the
/// transition rest that only exists because of it: the one after the warm-up and the one before the cool-down. Pure and deterministic.
/// </summary>
public static class PureWorkoutSplit
{
    /// <summary>The split of a plan as it is; prepare a stored plan with <see cref="PureCalmBlocks.Preview"/> first.</summary>
    public static WorkoutTimeSplit Of(WorkoutPlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        var warmUp = plan.WarmUp is { } first ? first.Duration + first.RestAfter : TimeSpan.Zero;
        var coolDown = plan.CoolDown is { } last ? plan.Rounds[^1].RestAfter + last.Duration : TimeSpan.Zero;
        return new WorkoutTimeSplit(warmUp, plan.TotalDuration - warmUp - coolDown, coolDown);
    }

    /// <summary>The same split of a workout's written outline, used by the summary page.</summary>
    public static WorkoutTimeSplit Of(WorkoutOutline outline)
    {
        ArgumentNullException.ThrowIfNull(outline);
        var blocks = outline.Blocks;
        var warmUp = blocks is [{ Kind: WorkoutBlockKind.WarmUp } first, ..] ? first.Duration + first.RestAfter : TimeSpan.Zero;
        var coolDown = blocks is [.., var previous, { Kind: WorkoutBlockKind.CoolDown } last] ? previous.RestAfter + last.Duration : TimeSpan.Zero;
        return new WorkoutTimeSplit(warmUp, outline.TotalDuration - warmUp - coolDown, coolDown);
    }
}
