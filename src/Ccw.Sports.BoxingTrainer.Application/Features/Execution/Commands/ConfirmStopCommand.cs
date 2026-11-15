namespace Ccw.Sports.BoxingTrainer.Application.Features.Execution.Commands;

/// <summary>Ends the workout after a <see cref="RequestStopCommand"/>: it becomes Interrupted and the training done so far is recorded as a partial session. Ignored without a pending request.</summary>
public sealed record ConfirmStopCommand;
