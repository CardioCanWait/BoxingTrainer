using Ccw.Boxing.BoxingTrainer.Domain.Execution;

namespace Ccw.Boxing.BoxingTrainer.Primitives.Features.Execution;

/// <summary>
/// The legal-transition table of a running workout. Pure: given the current state, a trigger and (for a resume) the
/// state the pause interrupted, it says which state comes next or that the move is illegal. Preparing, Active and
/// Resting can pause; a pause remembers where it came from; Completed and Interrupted are terminal and accept nothing.
/// The execution engine asks this table before every state change so illegal moves (resuming while active, resting
/// from a pause, anything after the end) cannot happen.
/// </summary>
public static class PureExecutionStateMachine
{
    /// <summary>True for <see cref="WorkoutExecutionState.Completed"/> and <see cref="WorkoutExecutionState.Interrupted"/>.</summary>
    public static bool IsTerminal(WorkoutExecutionState state) =>
        state is WorkoutExecutionState.Completed or WorkoutExecutionState.Interrupted;

    /// <summary>
    /// Applies <paramref name="trigger"/>. Returns false (and <paramref name="next"/> equal to <paramref name="current"/>) when the
    /// move is illegal.
    /// </summary>
    /// <param name="current">State now.</param>
    /// <param name="trigger">What happened.</param>
    /// <param name="pausedFrom">For <see cref="ExecutionTrigger.Resume"/>: the state that was paused (Preparing, Active or Resting).</param>
    /// <param name="next">State after the move.</param>
    public static bool TryApply(WorkoutExecutionState current, ExecutionTrigger trigger, WorkoutExecutionState? pausedFrom, out WorkoutExecutionState next)
    {
        var target = (current, trigger) switch
        {
            (WorkoutExecutionState.Preparing, ExecutionTrigger.Begin) => WorkoutExecutionState.Active,
            (WorkoutExecutionState.Preparing or WorkoutExecutionState.Active or WorkoutExecutionState.Resting, ExecutionTrigger.Pause) => WorkoutExecutionState.Paused,
            (WorkoutExecutionState.Paused, ExecutionTrigger.Resume) when pausedFrom is WorkoutExecutionState.Preparing or WorkoutExecutionState.Active or WorkoutExecutionState.Resting => pausedFrom.Value,
            (WorkoutExecutionState.Active, ExecutionTrigger.StartRest) => WorkoutExecutionState.Resting,
            (WorkoutExecutionState.Resting, ExecutionTrigger.EndRest) => WorkoutExecutionState.Active,
            (WorkoutExecutionState.Active or WorkoutExecutionState.Resting, ExecutionTrigger.Finish) => WorkoutExecutionState.Completed,
            (not (WorkoutExecutionState.Completed or WorkoutExecutionState.Interrupted), ExecutionTrigger.Interrupt) => WorkoutExecutionState.Interrupted,
            _ => (WorkoutExecutionState?)null,
        };

        next = target ?? current;
        return target is not null;
    }
}
