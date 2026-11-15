namespace Ccw.Sports.BoxingTrainer.Application.Features.Execution.Commands;

/// <summary>
/// First step of ending a workout early: the workout is paused and flagged as awaiting confirmation, so a stray tap can
/// never end it. <see cref="ConfirmStopCommand"/> ends it, <see cref="CancelStopCommand"/> carries on.
/// </summary>
public sealed record RequestStopCommand;
