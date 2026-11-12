namespace Ccw.Boxing.BoxingTrainer.Application.Features.Execution.Commands;

/// <summary>Pauses the running workout: the training clock stops and speech is cut off. Ignored when nothing can be paused.</summary>
public sealed record PauseWorkoutCommand;
