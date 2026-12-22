using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Execution;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Workouts;

/// <summary>
/// Identifies legacy repetitive or long-block workouts that should not resume from a saved checkpoint. It also validates called-plan style when authored
/// plans are read. The favorite store keeps saved plans unchanged and does not rebuild them. Authored plans (<see cref="WorkoutPlan.IsAuthored"/>)
/// are never judged: their author decides how much they repeat.
/// </summary>
public static class PureWorkoutStyle
{
    private static readonly TimeSpan LongestRepeatedBlock = TimeSpan.FromSeconds(30);

    /// <summary>Whether a plan uses a legacy execution shape that cannot be resumed as a current called workout.</summary>
    public static bool HasLegacyExecutionStyle(WorkoutPlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        return !plan.IsAuthored
            && (HasLegacyBlockStyle(plan.WarmUp)
                || plan.Rounds.Any(HasLegacyBlockStyle)
                || HasLegacyBlockStyle(plan.CoolDown));
    }

    private static bool HasLegacyBlockStyle(RoundPlan? block)
    {
        if (block is null)
        {
            return false;
        }

        DrillPlan? previous = null;
        var repeatedDuration = TimeSpan.Zero;
        foreach (var drill in block.Drills)
        {
            if (drill.ExecutionMode is not DrillExecutionMode.CalledCombination and not DrillExecutionMode.Conditioning)
            {
                return true;
            }

            if (drill.ExecutionMode == DrillExecutionMode.Conditioning && drill.Duration > LongestRepeatedBlock)
            {
                return true;
            }

            if (drill.ExecutionMode != DrillExecutionMode.CalledCombination || drill.IsFinisher)
            {
                if (drill.IsFinisher && drill.Duration > LongestRepeatedBlock)
                {
                    return true;
                }

                previous = null;
                repeatedDuration = TimeSpan.Zero;
                continue;
            }

            repeatedDuration = previous is not null && SameCombination(previous, drill)
                ? repeatedDuration + drill.Duration
                : drill.Duration;
            if (repeatedDuration > LongestRepeatedBlock)
            {
                return true;
            }

            previous = drill;
        }

        return false;
    }

    private static bool SameCombination(DrillPlan left, DrillPlan right) =>
        left.Techniques.SequenceEqual(right.Techniques);
}
