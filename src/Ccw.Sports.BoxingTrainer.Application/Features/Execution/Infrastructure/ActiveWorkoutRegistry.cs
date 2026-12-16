using Ccw.Sports.BoxingTrainer.Domain.Execution;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Execution;
using Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;

namespace Ccw.Sports.BoxingTrainer.Application.Features.Execution.Infrastructure;

/// <summary>
/// Holds the one workout that is currently running (or ran last) so the separate execution services (start,
/// live control, recovery) all act on the same run. It publishes the run's <see cref="WorkoutExecutionSnapshot"/>s and
/// refuses to begin a new run until the previous run's task has fully completed, including its closing announcement and
/// audio clean-up, so two runs never share the audio queue. Register as a singleton; thread-safe.
/// </summary>
public sealed class ActiveWorkoutRegistry
{
    private readonly IAppTaskRemovalPort? _appTaskRemoval;
    private readonly object _gate = new();
    private WorkoutRun? _run;
    private Task<WorkoutRunSummary>? _task;

    /// <summary>Tracks the active run and handles explicit operating-system task dismissal when the platform exposes that event.</summary>
    public ActiveWorkoutRegistry(IAppTaskRemovalPort? appTaskRemoval = null) => _appTaskRemoval = appTaskRemoval;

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

    /// <summary>Whether an external audio sample may use the shared queue: no run is active, or the current run is paused.</summary>
    public bool AllowsExternalAudio
    {
        get
        {
            lock (_gate)
            {
                return _task is not { IsCompleted: false } || _run?.Snapshot().State == WorkoutExecutionState.Paused;
            }
        }
    }

    /// <summary>The history entry being written by the active run, or null when no run is executing.</summary>
    public string? ActiveHistoryEntryId
    {
        get
        {
            lock (_gate)
            {
                return _task is { IsCompleted: false } ? _run?.HistoryEntryId : null;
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
            if (_appTaskRemoval is not null)
            {
                _appTaskRemoval.TaskRemoved += OnTaskRemovedAsync;
            }

            _task = CompleteAndUnsubscribeAsync(_run.ExecuteAsync());
            return _task;
        }
    }

    private async Task<WorkoutRunSummary> CompleteAndUnsubscribeAsync(Task<WorkoutRunSummary> execution)
    {
        try
        {
            return await execution.ConfigureAwait(false);
        }
        finally
        {
            if (_appTaskRemoval is not null)
            {
                _appTaskRemoval.TaskRemoved -= OnTaskRemovedAsync;
            }
        }
    }

    private async Task OnTaskRemovedAsync()
    {
        WorkoutRun? run;
        Task<WorkoutRunSummary>? task;
        lock (_gate)
        {
            task = _task is { IsCompleted: false } ? _task : null;
            run = task is null ? null : _run;
        }

        if (run is not null && task is not null)
        {
            run.Interrupt();
            await task.ConfigureAwait(false);
        }
    }
}
