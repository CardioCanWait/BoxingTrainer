using Ccw.Boxing.BoxingTrainer.Application.Features.Audio.Services;
using Ccw.Boxing.BoxingTrainer.Application.Features.Execution.Commands;
using Ccw.Boxing.BoxingTrainer.Application.Features.Execution.Infrastructure;

namespace Ccw.Boxing.BoxingTrainer.Application.Features.Execution.Services;

/// <summary>
/// Entry point of the workout runtime. It starts one workout at a time and exposes pause and resume plus live state:
/// <see cref="Snapshot"/> and <see cref="SnapshotChanged"/> let the screen show state, position and pace. The actual
/// timing, speech and state machine live in an internal per-run object, so a finished workout leaves nothing behind. Speech
/// goes through the shared <see cref="AudioInstructionService"/> and all time comes from <see cref="TimeProvider"/>, so tests
/// drive a whole workout with a virtual clock. Register as a singleton; starting is refused until the previous run has completely finished, including its closing announcement and audio clean-up, so two runs never share the audio queue.
/// </summary>
public sealed class WorkoutExecutionService(AudioInstructionService audio, TimeProvider timeProvider)
{
    private readonly object _gate = new();
    private WorkoutRun? _run;
    private Task<WorkoutRunSummary>? _runTask;

    /// <summary>Raised after every state or position change, from whichever thread caused it.</summary>
    public event EventHandler<WorkoutExecutionSnapshot>? SnapshotChanged;

    /// <summary>The current (or last) run's state; null before the first start.</summary>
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

    /// <summary>
    /// Runs the workout and completes when it reaches Completed or Interrupted. Cancelling <paramref name="cancellationToken"/>
    /// interrupts it (the returned task still completes normally with an Interrupted summary).
    /// </summary>
    /// <exception cref="InvalidOperationException">Another workout is still running.</exception>
    public Task<WorkoutRunSummary> Handle(StartWorkoutCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentNullException.ThrowIfNull(command.Plan);
        WorkoutRun run;
        lock (_gate)
        {
            if (_runTask is { IsCompleted: false })
            {
                throw new InvalidOperationException("A workout is already running.");
            }

            run = new WorkoutRun(command.Plan, audio, timeProvider, snapshot => SnapshotChanged?.Invoke(this, snapshot), cancellationToken);
            _run = run;
            _runTask = run.ExecuteAsync();
            return _runTask;
        }
    }

    /// <summary>Pauses the running workout; false when there is none or its state cannot pause.</summary>
    public bool Handle(PauseWorkoutCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        return Current()?.Pause() ?? false;
    }

    /// <summary>Resumes a paused workout; false when none is paused.</summary>
    public bool Handle(ResumeWorkoutCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        return Current()?.Resume() ?? false;
    }

    private WorkoutRun? Current()
    {
        lock (_gate)
        {
            return _run;
        }
    }
}
