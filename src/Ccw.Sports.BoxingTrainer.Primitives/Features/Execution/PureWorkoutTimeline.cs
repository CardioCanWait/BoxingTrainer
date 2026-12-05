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
/// each block, matching how <see cref="WorkoutPlan.TotalDuration"/> counts time. It also says how far into that planned time a
/// position of a run lies, which the engine uses to tell a workout abandoned early from one that was really taken. Pure and deterministic.
/// </summary>
public static class PureWorkoutTimeline
{
    /// <summary>Drills in workout order: warm-up, rounds, then cool-down.</summary>
    internal static IEnumerable<DrillPlan> AllDrills(WorkoutPlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        return Blocks(plan).SelectMany(block => block.Round.Drills);
    }

    /// <summary>
    /// The planned time that lies behind a position: everything before the block (or before the rest after it), skipped parts included, plus the time inside
    /// the current block or rest, which counts no further than its planned length however long it really ran.
    /// </summary>
    /// <param name="blocks">The running order, from <see cref="Blocks"/>.</param>
    /// <param name="blockIndex">Zero-based block of the position.</param>
    /// <param name="resting">True when the position is in the rest after that block.</param>
    /// <param name="segmentElapsed">Time inside that block or rest.</param>
    public static TimeSpan Position(IReadOnlyList<WorkoutBlock> blocks, int blockIndex, bool resting, TimeSpan segmentElapsed)
    {
        ArgumentNullException.ThrowIfNull(blocks);
        var block = blocks[blockIndex];
        var before = blocks.Take(blockIndex).Aggregate(TimeSpan.Zero, (sum, b) => sum + b.Round.Duration + b.RestAfter)
            + (resting ? block.Round.Duration : TimeSpan.Zero);
        var length = resting ? block.RestAfter : block.Round.Duration;
        return before + (segmentElapsed < length ? segmentElapsed : length);
    }

    /// <summary>True when <paramref name="position"/> has not reached half of the planned time of <paramref name="plan"/>.</summary>
    public static bool IsBeforeHalf(WorkoutPlan plan, TimeSpan position)
    {
        ArgumentNullException.ThrowIfNull(plan);
        return position * 2 < plan.TotalDuration;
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
