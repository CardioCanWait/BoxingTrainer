using Ccw.Boxing.BoxingTrainer.Domain.Workouts;

namespace Ccw.Boxing.BoxingTrainer.Primitives.Features.Execution;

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

/// <summary>Where inside a round a given elapsed time falls.</summary>
/// <param name="DrillIndex">Index of the drill; equals the drill count when the drills are used up and only the round's remaining time is left.</param>
/// <param name="OffsetInDrill">Time elapsed inside that drill (zero when past the drills).</param>
public readonly record struct DrillPosition(int DrillIndex, TimeSpan OffsetInDrill);

/// <summary>
/// Flattens a <see cref="WorkoutPlan"/> into the order the engine runs it (warm-up, rounds, cooldown) with the rest after
/// each block, matching how <see cref="WorkoutPlan.TotalDuration"/> counts time, and locates the drill that a given time
/// inside a round falls into (planned durations back to back). Pure and deterministic.
/// </summary>
public static class PureWorkoutTimeline
{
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

    /// <summary>Finds the drill containing <paramref name="elapsedInRound"/> (negative values count as zero).</summary>
    public static DrillPosition LocateDrill(RoundPlan round, TimeSpan elapsedInRound)
    {
        ArgumentNullException.ThrowIfNull(round);
        var remaining = elapsedInRound < TimeSpan.Zero ? TimeSpan.Zero : elapsedInRound;
        for (var i = 0; i < round.Drills.Length; i++)
        {
            var duration = round.Drills[i].Duration;
            if (remaining < duration)
            {
                return new DrillPosition(i, remaining);
            }

            remaining -= duration;
        }

        return new DrillPosition(round.Drills.Length, TimeSpan.Zero);
    }
}
