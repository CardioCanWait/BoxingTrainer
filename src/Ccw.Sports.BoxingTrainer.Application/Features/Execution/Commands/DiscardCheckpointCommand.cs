namespace Ccw.Sports.BoxingTrainer.Application.Features.Execution.Commands;

/// <summary>Throws away the stored checkpoint of an unfinished workout (the user declined to continue it).</summary>
public sealed record DiscardCheckpointCommand;
