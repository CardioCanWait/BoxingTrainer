using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Execution;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Workouts;

/// <summary>
/// Builds the <see cref="WorkoutOutline"/> behind the workout summary: the order, rests and drills the engine will run, taken from <see cref="PureWorkoutTimeline"/>
/// so the summary can never disagree with the workout that actually starts. Consecutive identical non-finisher called combinations are compressed with a repetition
/// count while preserving order. Pure and deterministic; it reads the plan only and never starts anything.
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
    /// Compresses adjacent identical non-finisher called combinations while retaining order and combined duration. The first run's cadence fields are retained,
    /// since cadence is not displayed for called combinations in the summary.
    /// </summary>
    /// <param name="drills">Ordered outline drills to compress.</param>
    /// <returns>A new ordered list in which repeated adjacent combinations carry a repetition count.</returns>
    public static IReadOnlyList<OutlineDrill> CompressAdjacentCalls(IReadOnlyList<OutlineDrill> drills)
    {
        ArgumentNullException.ThrowIfNull(drills);
        var result = new List<OutlineDrill>(drills.Count);
        foreach (var drill in drills)
        {
            var current = drill;
            if (result.Count > 0 && IsRepeatableCall(current) && Matches(result[^1], current))
            {
                var previous = result[^1];
                result[^1] = previous with
                {
                    Duration = previous.Duration + current.Duration,
                    RepetitionCount = previous.RepetitionCount + current.RepetitionCount,
                };
            }
            else
            {
                result.Add(current);
            }
        }

        return result;
    }

    private static IReadOnlyList<OutlineDrill> ToDrills(IReadOnlyList<DrillPlan> drills) =>
        CompressAdjacentCalls(drills.Select(ToDrill).ToArray());

    private static OutlineDrill ToDrill(DrillPlan drill) =>
        new(drill.ExecutionMode, drill.Techniques.ToArray(), drill.Duration, drill.CommandInterval, drill.RepeatInterval, drill.IsFinisher);

    private static bool IsRepeatableCall(OutlineDrill drill) =>
        drill.Mode == DrillExecutionMode.CalledCombination && !drill.IsFinisher;

    private static bool Matches(OutlineDrill previous, OutlineDrill current) =>
        IsRepeatableCall(previous)
        && previous.Mode == current.Mode
        && previous.Techniques.Select(technique => technique.TechniqueId)
            .SequenceEqual(current.Techniques.Select(technique => technique.TechniqueId), StringComparer.Ordinal);
}
