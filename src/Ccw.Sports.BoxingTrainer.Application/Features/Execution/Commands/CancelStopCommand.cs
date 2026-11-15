namespace Ccw.Sports.BoxingTrainer.Application.Features.Execution.Commands;

/// <summary>Withdraws a pending <see cref="RequestStopCommand"/> and resumes the workout if the request had paused it. Ignored without a pending request.</summary>
public sealed record CancelStopCommand;
