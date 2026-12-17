using Ccw.Sports.BoxingTrainer.Primitives.Features.Execution;
using Ccw.Sports.BoxingTrainer.Application.Features.Execution.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Execution.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Execution.Services;
using Ccw.Sports.BoxingTrainer.Domain.Audio;
using Ccw.Sports.BoxingTrainer.Domain.Execution;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;

namespace Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;

/// <summary>
/// The workout screen's single doorway to the execution engine. It gathers the engine's start, live-control and recovery services behind one
/// small surface so the view model depends on one collaborator, keeps no state of its own, and turns the engine's commands into plain method calls
/// (<c>Pause()</c>, <c>Slower()</c>, <c>Skip()</c>). Every method returns whether the engine accepted it; the engine ignores a request that makes no
/// sense in its current state, for example a pace change during the get-ready lead-in.
/// </summary>
public sealed class ActiveWorkoutCoordinator(
    WorkoutExecutionService engine,
    WorkoutControlService controls,
    WorkoutRecoveryService recovery,
    WorkoutCueStyleService cueStyles,
    WorkoutSettingsRefreshService? settingsRefresh = null)
{
    /// <summary>Raised after every state or position change of the run, from whichever thread caused it.</summary>
    public event EventHandler<WorkoutExecutionSnapshot>? SnapshotChanged
    {
        add => engine.SnapshotChanged += value;
        remove => engine.SnapshotChanged -= value;
    }

    /// <summary>Live view of the current (or last) run; null before the first start.</summary>
    public WorkoutExecutionSnapshot? Snapshot => engine.Snapshot;

    /// <summary>The history entry associated with a workout that is currently executing.</summary>
    public string? ActiveHistoryEntryId => engine.ActiveHistoryEntryId;

    /// <summary>Runs the workout (optionally continuing a checkpoint) and completes when it ends; cancelling the token interrupts it.</summary>
    public Task<WorkoutRunSummary> StartAsync(WorkoutPlan plan, WorkoutCheckpoint? resumeFrom, CancellationToken cancellationToken) =>
        engine.Handle(new StartWorkoutCommand(plan, resumeFrom), cancellationToken);

    /// <summary>Pauses the workout.</summary>
    public bool Pause() => controls.Handle(new PauseWorkoutCommand());

    /// <summary>Resumes a paused workout.</summary>
    public bool Resume() => controls.Handle(new ResumeWorkoutCommand());

    /// <summary>Slows the commands down one step; true when the pace changed.</summary>
    public bool Slower() => controls.Handle(new AdjustPaceCommand(PaceDirection.Slower)) is not null;

    /// <summary>Speeds the commands up one step; true when the pace changed.</summary>
    public bool Faster() => controls.Handle(new AdjustPaceCommand(PaceDirection.Faster)) is not null;

    /// <summary>Skips the warm-up, round, rest or cool-down being run.</summary>
    public bool Skip() => controls.Handle(new SkipSegmentCommand());

    /// <summary>Switches between calling punches by name and by number, from the next command, and returns the new style.</summary>
    public TechniqueCueStyle ToggleCueStyle() => cueStyles.Handle(new ToggleCueStyleCommand());

    /// <summary>Applies saved coach settings (command spacing, voice speed, cue style and warm-up explanation) to the live run; disabling explanation cancels its in-flight audio. False when no run is under way.</summary>
    public bool RefreshSettings() => settingsRefresh?.Handle(new RefreshWorkoutSettingsCommand()) ?? false;

    /// <summary>First step of ending early: pauses and flags the stop as awaiting confirmation.</summary>
    public bool RequestStop() => controls.Handle(new RequestStopCommand());

    /// <summary>Ends the workout after <see cref="RequestStop"/>.</summary>
    public bool ConfirmStop() => controls.Handle(new ConfirmStopCommand());

    /// <summary>Withdraws a pending stop request and carries on.</summary>
    public bool CancelStop() => controls.Handle(new CancelStopCommand());

    /// <summary>The checkpoint of a workout that was cut short, or null.</summary>
    public Task<WorkoutCheckpoint?> PendingCheckpointAsync(CancellationToken cancellationToken) =>
        recovery.Handle(new GetPendingCheckpointQuery(), cancellationToken);

    /// <summary>Throws away the stored checkpoint.</summary>
    public Task DiscardCheckpointAsync(CancellationToken cancellationToken) =>
        recovery.Handle(new DiscardCheckpointCommand(), cancellationToken);
}
