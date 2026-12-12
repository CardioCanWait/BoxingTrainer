using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Execution;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Workouts;

/// <summary>
/// Identifies legacy repetitive or long-block workouts that should not resume from a saved checkpoint. It also validates called-plan style when authored
/// plans are read. The favorite store keeps saved plans unchanged and does not rebuild them.
/// </summary>
public static class PureWorkoutStyle
{
    private static readonly TimeSpan LongestRepeatedBlock = TimeSpan.FromSeconds(30);

    /// <summary>Whether a plan uses a legacy execution shape that cannot be resumed as a current called workout.</summary>
    public static bool HasLegacyExecutionStyle(WorkoutPlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        return PureWorkoutTimeline.AllDrills(plan).Any(drill => drill.ExecutionMode switch
        {
            DrillExecutionMode.CalledCombination => drill.IsFinisher && drill.Duration > LongestRepeatedBlock,
            DrillExecutionMode.Conditioning => drill.Duration > LongestRepeatedBlock,
            _ => true,
        });
    }
}
