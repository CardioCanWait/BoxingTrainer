using Ccw.Boxing.BoxingTrainer.Application.Features.Execution.Commands;
using Ccw.Boxing.BoxingTrainer.Application.Features.Execution.Infrastructure;

namespace Ccw.Boxing.BoxingTrainer.Application.Features.Execution.Services;

/// <summary>
/// The live controls of a running workout: pause, resume and the Slower/Faster pace buttons. Each acts on the run held by the
/// <see cref="ActiveWorkoutRegistry"/> and is ignored (false / null) when nothing is running or the state does not allow it. A pace
/// change lets the command being spoken finish, re-times later commands and never changes the round length.
/// </summary>
public sealed class WorkoutPlaybackControlService(ActiveWorkoutRegistry registry)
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
}
