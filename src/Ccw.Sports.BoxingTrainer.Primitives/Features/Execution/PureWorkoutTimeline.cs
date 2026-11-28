using Ccw.Sports.BoxingTrainer.Domain.Workouts;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Execution;

/// <summary>Role of a block in the running order.</summary>
public enum WorkoutBlockKind
{
    /// <summary>The optional warm-up.</summary>
    WarmUp = 1,

    /// <summary>A main round.</summary>
    Round = 2,

    /// <summary>The optional cooldown.</summary>
    CoolDown = 3,
}

/// <summary>One block of the running order: its position, role, the round plan, and the rest that follows it.</summary>
/// <param name="Index">Zero-based position among warm-up, rounds and cooldown.</param>
/// <param name="Kind">Role of the block.</param>
/// <param name="Round">The plan of the block.</param>
/// <param name="RestAfter">Rest after the block; zero for the last block (no trailing rest) and when none is planned.</param>
public sealed record WorkoutBlock(int Index, WorkoutBlockKind Kind, RoundPlan Round, TimeSpan RestAfter);

/// <summary>
/// Flattens a <see cref="WorkoutPlan"/> into the order the engine runs it (warm-up, rounds, cooldown) with the rest after
/// each block, matching how <see cref="WorkoutPlan.TotalDuration"/> counts time. Pure and deterministic.
/// </summary>
public static class PureWorkoutTimeline
{
    /// <summary>Drills in workout order: warm-up, rounds, then cool-down.</summary>
    internal static IEnumerable<DrillPlan> AllDrills(WorkoutPlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        return Blocks(plan).SelectMany(block => block.Round.Drills);
    }

    /// <summary>The blocks in running order.</summary>
    public static IReadOnlyList<WorkoutBlock> Blocks(WorkoutPlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        var sequence = new List<(WorkoutBlockKind Kind, RoundPlan Round)>();
        if (plan.WarmUp is not null)
        {
            sequence.Add((WorkoutBlockKind.WarmUp, plan.WarmUp));
        }

        sequence.AddRange(plan.Rounds.Select(r => (WorkoutBlockKind.Round, r)));
        if (plan.CoolDown is not null)
        {
            sequence.Add((WorkoutBlockKind.CoolDown, plan.CoolDown));
        }

        return sequence.Select((b, i) => new WorkoutBlock(i, b.Kind, b.Round, i == sequence.Count - 1 ? TimeSpan.Zero : b.Round.RestAfter)).ToArray();
    }
}
