namespace Ccw.Sports.BoxingTrainer.Application.Features.Execution.Commands;

/// <summary>Sets the exact pace selected in Settings on a live workout.</summary>
public sealed record SetWorkoutPaceCommand(int PacePercent);
