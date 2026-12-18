using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Execution;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Workouts;

/// <summary>
/// Builds the <see cref="WorkoutOutline"/> behind the workout summary: the order, rests and drills the engine will run, taken from <see cref="PureWorkoutTimeline"/>
/// so the summary can never disagree with the workout that actually starts. Repeated contiguous cycles of non-finisher called combinations are compressed with per-combination
/// repetition counts while preserving order. Pure and deterministic; it reads the plan only and never starts anything.
/// </summary>
public static class PureWorkoutOutline
{
    /// <summary>Describes the workout block by block in running order.</summary>
    public static WorkoutOutline Create(WorkoutPlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        var roundNumber = 0;
        var blocks = PureWorkoutTimeline.Blocks(plan)
            .Select(block => new OutlineBlock(
                block.Kind,
                block.Kind == WorkoutBlockKind.Round ? ++roundNumber : null,
                block.Round.Focus,
                block.Round.Duration,
                block.Round.Intervals,
                ToDrills(block.Round.Drills),
                block.RestAfter))
            .ToArray();
        return new WorkoutOutline(plan.Objective, plan.TrainingMode, plan.Intensity, plan.Rounds.Length, plan.TotalDuration, blocks);
    }

    /// <summary>
    /// Compresses adjacent identical calls and exact repeated contiguous cycles of non-finisher called combinations while retaining order and combined duration. The first
    /// call's cadence fields are retained, since cadence is not displayed for called combinations in the summary. Other drill modes and finishers split cycles.
    /// </summary>
    /// <param name="drills">Ordered outline drills to compress.</param>
    /// <returns>A new ordered list in which repeated combinations and exact repeated cycles carry per-combination repetition counts.</returns>
    public static IReadOnlyList<OutlineDrill> CompressRepeatedCalls(IReadOnlyList<OutlineDrill> drills)
    {
        ArgumentNullException.ThrowIfNull(drills);
        var adjacentCompressed = CompressAdjacentMatches(drills);
        var result = new List<OutlineDrill>(adjacentCompressed.Count);
        var index = 0;
        while (index < adjacentCompressed.Count)
        {
            if (!IsRepeatableCall(adjacentCompressed[index]))
            {
                result.Add(adjacentCompressed[index++]);
                continue;
            }

            var runEnd = index + 1;
            while (runEnd < adjacentCompressed.Count && IsRepeatableCall(adjacentCompressed[runEnd]))
            {
                runEnd++;
            }

            while (index < runEnd)
            {
                var (cycleLength, repeatCount) = FindRepeatedCycle(adjacentCompressed, index, runEnd);
                if (repeatCount == 1)
                {
                    result.Add(adjacentCompressed[index++]);
                    continue;
                }

                for (var offset = 0; offset < cycleLength; offset++)
                {
                    var combined = adjacentCompressed[index + offset];
                    for (var repeat = 1; repeat < repeatCount; repeat++)
                    {
                        combined = Combine(combined, adjacentCompressed[index + repeat * cycleLength + offset]);
                    }

                    result.Add(combined);
                }

                index += cycleLength * repeatCount;
            }
        }

        return result;
    }

    private static IReadOnlyList<OutlineDrill> ToDrills(IReadOnlyList<DrillPlan> drills) =>
        CompressRepeatedCalls(drills.Select(ToDrill).ToArray());

    private static OutlineDrill ToDrill(DrillPlan drill) =>
        new(drill.ExecutionMode, drill.Techniques.ToArray(), drill.Duration, drill.CommandInterval, drill.RepeatInterval, drill.IsFinisher);

    private static bool IsRepeatableCall(OutlineDrill drill) =>
        drill.Mode == DrillExecutionMode.CalledCombination && !drill.IsFinisher;

    private static IReadOnlyList<OutlineDrill> CompressAdjacentMatches(IReadOnlyList<OutlineDrill> drills)
    {
        var result = new List<OutlineDrill>(drills.Count);
        foreach (var current in drills)
        {
            if (result.Count > 0 && IsRepeatableCall(current) && Matches(result[^1], current))
            {
                result[^1] = Combine(result[^1], current);
            }
            else
            {
                result.Add(current);
            }
        }

        return result;
    }

    private static (int CycleLength, int RepeatCount) FindRepeatedCycle(IReadOnlyList<OutlineDrill> drills, int start, int end)
    {
        var remaining = end - start;
        var bestLength = 0;
        var bestRepeatCount = 1;
        for (var cycleLength = 1; cycleLength * 2 <= remaining; cycleLength++)
        {
            var repeatCount = 1;
            while (start + cycleLength * (repeatCount + 1) <= end
                && CycleMatches(drills, start, cycleLength, repeatCount))
            {
                repeatCount++;
            }

            var repeatedLength = cycleLength * repeatCount;
            var bestRepeatedLength = bestLength * bestRepeatCount;
            if (repeatCount > 1
                && (repeatedLength > bestRepeatedLength || (repeatedLength == bestRepeatedLength && cycleLength < bestLength)))
            {
                bestLength = cycleLength;
                bestRepeatCount = repeatCount;
            }
        }

        return bestLength == 0 ? (1, 1) : (bestLength, bestRepeatCount);
    }

    private static bool CycleMatches(IReadOnlyList<OutlineDrill> drills, int start, int cycleLength, int repeatIndex)
    {
        var repeatStart = start + cycleLength * repeatIndex;
        for (var offset = 0; offset < cycleLength; offset++)
        {
            if (!MatchesCycleStage(drills[start + offset], drills[repeatStart + offset]))
            {
                return false;
            }
        }

        return true;
    }

    private static bool MatchesCycleStage(OutlineDrill first, OutlineDrill next) =>
        first.RepetitionCount == 1
        && next.RepetitionCount == 1
        && first.Duration == next.Duration
        && first.CommandInterval == next.CommandInterval
        && first.RepeatInterval == next.RepeatInterval
        && Matches(first, next);

    private static OutlineDrill Combine(OutlineDrill first, OutlineDrill next) =>
        first with
        {
            Duration = first.Duration + next.Duration,
            RepetitionCount = first.RepetitionCount + next.RepetitionCount,
        };

    private static bool Matches(OutlineDrill previous, OutlineDrill current)
    {
        if (!IsRepeatableCall(previous)
            || previous.Mode != current.Mode
            || previous.Techniques.Count != current.Techniques.Count)
        {
            return false;
        }

        for (var index = 0; index < previous.Techniques.Count; index++)
        {
            if (!StringComparer.Ordinal.Equals(previous.Techniques[index].TechniqueId, current.Techniques[index].TechniqueId))
            {
                return false;
            }
        }

        return true;
    }
}
