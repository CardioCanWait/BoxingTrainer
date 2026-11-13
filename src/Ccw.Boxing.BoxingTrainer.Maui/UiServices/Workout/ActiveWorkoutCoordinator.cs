using Ccw.Boxing.BoxingTrainer.Application.Features.Execution;
using Ccw.Boxing.BoxingTrainer.Application.Features.Execution.Commands;
using Ccw.Boxing.BoxingTrainer.Application.Features.Execution.Queries;
using Ccw.Boxing.BoxingTrainer.Application.Features.Execution.Services;
using Ccw.Boxing.BoxingTrainer.Domain.Execution;
using Ccw.Boxing.BoxingTrainer.Domain.Workouts;

namespace Ccw.Boxing.BoxingTrainer.Maui.UiServices.Workout;

/// <summary>
/// The workout screen's single doorway to the execution engine. It gathers the engine's start, playback-control, drill, stop and recovery services behind one
/// small surface so the view model depends on one collaborator, keeps no state of its own, and turns the engine's commands into plain method calls
/// (<c>Pause()</c>, <c>Slower()</c>, <c>SkipDrill()</c>). Every method returns whether the engine accepted it; the engine ignores a request that makes no
/// sense in its current state, for example a pace change during the get-ready lead-in.
/// </summary>
public sealed class ActiveWorkoutCoordinator(
    WorkoutExecutionService engine,
    WorkoutPlaybackControlService playback,
    WorkoutDrillService drills,
    WorkoutStopService stop,
    WorkoutRecoveryService recovery)
{
    /// <summary>Raised after every state or position change of the run, from whichever thread caused it.</summary>
    public event EventHandler<WorkoutExecutionSnapshot>? SnapshotChanged
    {
        add => engine.SnapshotChanged += value;
        remove => engine.SnapshotChanged -= value;
    }

    /// <summary>Live view of the current (or last) run; null before the first start.</summary>
    public WorkoutExecutionSnapshot? Snapshot => engine.Snapshot;

    /// <summary>Runs the workout (optionally continuing a checkpoint) and completes when it ends; cancelling the token interrupts it.</summary>
    public Task<WorkoutRunSummary> StartAsync(WorkoutPlan plan, WorkoutCheckpoint? resumeFrom, CancellationToken cancellationToken) =>
        engine.Handle(new StartWorkoutCommand(plan, resumeFrom), cancellationToken);

    /// <summary>Pauses the workout.</summary>
    public bool Pause() => playback.Handle(new PauseWorkoutCommand());

    /// <summary>Resumes a paused workout.</summary>
    public bool Resume() => playback.Handle(new ResumeWorkoutCommand());

    /// <summary>Slows the commands down one step; true when the pace changed.</summary>
    public bool Slower() => playback.Handle(new AdjustPaceCommand(PaceDirection.Slower)) is not null;

    /// <summary>Speeds the commands up one step; true when the pace changed.</summary>
    public bool Faster() => playback.Handle(new AdjustPaceCommand(PaceDirection.Faster)) is not null;

    /// <summary>Skips the drill being run.</summary>
    public bool SkipDrill() => drills.Handle(new SkipDrillCommand());

    /// <summary>First step of ending early: pauses and flags the stop as awaiting confirmation.</summary>
    public bool RequestStop() => stop.Handle(new RequestStopCommand());

    /// <summary>Ends the workout after <see cref="RequestStop"/>.</summary>
    public bool ConfirmStop() => stop.Handle(new ConfirmStopCommand());

    /// <summary>Withdraws a pending stop request and carries on.</summary>
    public bool CancelStop() => stop.Handle(new CancelStopCommand());

    /// <summary>The checkpoint of a workout that was cut short, or null.</summary>
    public Task<WorkoutCheckpoint?> PendingCheckpointAsync(CancellationToken cancellationToken) =>
        recovery.Handle(new GetPendingCheckpointQuery(), cancellationToken);

    /// <summary>Throws away the stored checkpoint.</summary>
    public Task DiscardCheckpointAsync(CancellationToken cancellationToken) =>
        recovery.Handle(new DiscardCheckpointCommand(), cancellationToken);
}
