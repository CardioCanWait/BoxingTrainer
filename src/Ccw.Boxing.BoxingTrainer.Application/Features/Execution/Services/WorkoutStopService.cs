using Ccw.Boxing.BoxingTrainer.Application.Features.Execution.Commands;
using Ccw.Boxing.BoxingTrainer.Application.Features.Execution.Infrastructure;

namespace Ccw.Boxing.BoxingTrainer.Application.Features.Execution.Services;

/// <summary>
/// Accidental-termination protection: ending a workout early takes two steps. <see cref="RequestStopCommand"/> pauses it and flags
/// it as awaiting confirmation; <see cref="ConfirmStopCommand"/> then ends it (Interrupted, partial session recorded, checkpoint
/// cleared) and <see cref="CancelStopCommand"/> carries on. Acts on the run held by the <see cref="ActiveWorkoutRegistry"/>.
/// </summary>
public sealed class WorkoutStopService(ActiveWorkoutRegistry registry)
{
    /// <summary>Pauses the workout and asks for confirmation; false when nothing can be stopped or a request is already pending.</summary>
    public bool Handle(RequestStopCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        return registry.Current?.RequestStop() ?? false;
    }

    /// <summary>Ends the workout after a stop request; false without a pending request.</summary>
    public bool Handle(ConfirmStopCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        return registry.Current?.ConfirmStop() ?? false;
    }

    /// <summary>Withdraws a pending stop request; false without one.</summary>
    public bool Handle(CancelStopCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        return registry.Current?.CancelStop() ?? false;
    }
}
