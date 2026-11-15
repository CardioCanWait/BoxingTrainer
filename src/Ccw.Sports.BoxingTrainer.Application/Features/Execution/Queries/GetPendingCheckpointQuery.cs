namespace Ccw.Sports.BoxingTrainer.Application.Features.Execution.Queries;

/// <summary>Asks for the checkpoint of a workout that was cut short, if any, so the app can offer to continue it.</summary>
public sealed record GetPendingCheckpointQuery;
