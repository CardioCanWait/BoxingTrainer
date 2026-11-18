using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Execution;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Workouts;

/// <summary>
/// Builds the <see cref="WorkoutOutline"/> behind the workout summary: the order, rests and drills the engine will run, taken from <see cref="PureWorkoutTimeline"/>
/// so the summary can never disagree with the workout that actually starts. Pure and deterministic; it reads the plan only and never starts anything.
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
                block.Round.Drills.Select(ToDrill).ToArray(),
                block.RestAfter))
            .ToArray();
        return new WorkoutOutline(plan.Objective, plan.TrainingMode, plan.Intensity, plan.Rounds.Length, plan.TotalDuration, blocks);
    }

    private static OutlineDrill ToDrill(DrillPlan drill) =>
        new(drill.ExecutionMode, drill.Techniques.ToArray(), drill.Duration, drill.CommandInterval, drill.RepeatInterval, drill.IsFinisher);
}
