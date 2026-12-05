namespace Ccw.Sports.BoxingTrainer.Application.Features.Execution.Commands;

/// <summary>
/// Ends the part of the workout being run, with its remaining time, so the workout carries on after it: the warm-up, a round (its rest follows), the rest
/// between rounds or the cool-down. Handled by <c>WorkoutControlService</c>.
/// </summary>
public sealed record SkipSegmentCommand;
