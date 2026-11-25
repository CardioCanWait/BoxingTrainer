using Ccw.Sports.BoxingTrainer.Application.Features.Execution.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Execution.Infrastructure;

namespace Ccw.Sports.BoxingTrainer.Application.Features.Execution.Services;

/// <summary>
/// The live controls of a running workout, one handler per button of the workout screen: pause, resume, the Slower/Faster pace steps, skipping the drill being
/// run or the whole warm-up or cool-down, and the two-step stop. Each acts on the run held by the <see cref="ActiveWorkoutRegistry"/> and is ignored (false / null) when nothing is running or the
/// state does not allow it. A pace change lets the command being spoken finish, re-times later commands and never changes the round length. Ending early is
/// protected against accidents: <see cref="RequestStopCommand"/> pauses the workout and flags it as awaiting confirmation; <see cref="ConfirmStopCommand"/> then
/// ends it (Interrupted, partial session recorded, checkpoint cleared) and <see cref="CancelStopCommand"/> carries on. Starting a run is
/// <see cref="WorkoutExecutionService"/>. Register as a singleton.
/// </summary>
public sealed class WorkoutControlService(ActiveWorkoutRegistry registry)
{
    /// <summary>Pauses the running workout; false when there is none or its state cannot pause.</summary>
    public bool Handle(PauseWorkoutCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        return registry.Current?.Pause() ?? false;
    }

    /// <summary>Resumes a paused workout; false when none is paused.</summary>
    public bool Handle(ResumeWorkoutCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        return registry.Current?.Resume() ?? false;
    }

    /// <summary>Moves the pace one step; returns the new pace, or null when nothing is running, the state does not allow it or the end of the ladder was reached.</summary>
    public int? Handle(AdjustPaceCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        return registry.Current?.AdjustPace(command.Direction);
    }

    /// <summary>Skips the drill being run and moves on to the next one; false when there is no running drill to skip.</summary>
    public bool Handle(SkipDrillCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        return registry.Current?.SkipDrill() ?? false;
    }

    /// <summary>Ends the warm-up or cool-down being run; false during rounds, rests and whenever no such block is running.</summary>
    public bool Handle(SkipBlockCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        return registry.Current?.SkipBlock() ?? false;
    }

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
