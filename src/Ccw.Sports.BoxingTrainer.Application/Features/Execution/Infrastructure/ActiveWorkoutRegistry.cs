using Ccw.Sports.BoxingTrainer.Primitives.Features.Execution;

namespace Ccw.Sports.BoxingTrainer.Application.Features.Execution.Infrastructure;

/// <summary>
/// Holds the one workout that is currently running (or ran last) so the separate execution services (start,
/// live control, recovery) all act on the same run. It publishes the run's <see cref="WorkoutExecutionSnapshot"/>s and
/// refuses to begin a new run until the previous run's task has fully completed, including its closing announcement and
/// audio clean-up, so two runs never share the audio queue. Register as a singleton; thread-safe.
/// </summary>
public sealed class ActiveWorkoutRegistry
{
    private readonly object _gate = new();
    private WorkoutRun? _run;
    private Task<WorkoutRunSummary>? _task;

    /// <summary>Raised after every state or position change of the run, from whichever thread caused it.</summary>
    public event EventHandler<WorkoutExecutionSnapshot>? SnapshotChanged;

    /// <summary>State of the current (or last) run; null before the first start.</summary>
    public WorkoutExecutionSnapshot? Snapshot
    {
        get
        {
            lock (_gate)
            {
                return _run?.Snapshot();
            }
        }
    }

    /// <summary>True from the start of a run until its task has fully completed, so including its closing announcement after the workout itself is over.</summary>
    public bool IsRunning
    {
        get
        {
            lock (_gate)
            {
                return _task is { IsCompleted: false };
            }
        }
    }

    internal WorkoutRun? Current
    {
        get
        {
            lock (_gate)
            {
                return _run;
            }
        }
    }

    /// <summary>Interrupts the active run when the platform reports that the user removed the app task.</summary>
    internal bool InterruptCurrent()
    {
        WorkoutRun? run;
        lock (_gate)
        {
            run = _task is { IsCompleted: false } ? _run : null;
        }

        if (run is null)
        {
            return false;
        }

        try
        {
            run.Interrupt();
            return true;
        }
        catch (ObjectDisposedException)
        {
            // The run finished while the task-removal callback was being delivered.
            return false;
        }
    }

    /// <summary>Creates and starts a run via <paramref name="create"/> (given the snapshot publisher); throws when the previous run is still going.</summary>
    internal Task<WorkoutRunSummary> Begin(Func<Action<WorkoutExecutionSnapshot>, WorkoutRun> create)
    {
        lock (_gate)
        {
            if (_task is { IsCompleted: false })
            {
                throw new InvalidOperationException("A workout is already running.");
            }

            _run = create(snapshot => SnapshotChanged?.Invoke(this, snapshot));
            _task = _run.ExecuteAsync();
            return _task;
        }
    }
}
