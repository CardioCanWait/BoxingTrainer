using Ccw.Sports.BoxingTrainer.Application.Features.Adaptation.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Adaptation.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Audio.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Audio.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Execution.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Execution.Infrastructure;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services;
using Ccw.Sports.BoxingTrainer.Domain.Audio;
using Ccw.Sports.BoxingTrainer.Domain.Execution;
using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Execution;

namespace Ccw.Sports.BoxingTrainer.Application.Features.Execution.Services;

/// <summary>
/// Starts a workout run: from the beginning (at the pace the post-workout answers have settled on, from <see cref="FeedbackAdaptationService"/>; normal when the head provides none), or from a checkpoint to continue an interrupted workout (the run then begins paused
/// so nothing is spoken before the user is ready). The technique cue style (names or numbers, from <see cref="VoiceCueStyleService"/>; names when the head provides none) is read when the run starts and can be switched while it runs through <see cref="WorkoutCueStyleService"/>. The user's stance (from <see cref="FighterStanceService"/>; orthodox when the head provides none) is read when the run starts and kept for the whole run. Whether the warm-up explains the workout (<see cref="WarmUpExplanationService"/>; never when the head provides none) is read at the start too. A run that is completed or stopped for good moves <see cref="WarmUpDrawService"/> on, so the next workout gets another warm-up. While a run lasts it holds the platform's <see cref="IAudioSessionPort"/> session, when the head provides one, so speech continues with the screen locked. The run itself (training clock, spoken commands through
/// <see cref="AudioInstructionService"/>, state machine, history recording, checkpointing) is an internal object registered in the
/// <see cref="ActiveWorkoutRegistry"/>; the live controls (pause, resume, pace, skip, the two-step stop) live in
/// <see cref="WorkoutControlService"/> and checkpoint lookup in <see cref="WorkoutRecoveryService"/>. The optional
/// <see cref="IAppTaskRemovalPort"/> interrupts an Android run while its task is active, preserving the checkpoint while leaving ordinary background
/// coaching alone. The task-removal subscription exists only while a workout is running. All time comes from <see cref="TimeProvider"/>, so tests drive
/// a whole workout with a virtual clock. Register as a singleton.
/// </summary>
public sealed class WorkoutExecutionService(
    AudioInstructionService audio,
    IWorkoutHistoryPort history,
    IWorkoutCheckpointPort checkpoints,
    ActiveWorkoutRegistry registry,
    TimeProvider timeProvider,
    IAudioSessionPort? audioSession = null,
    VoiceCueStyleService? voiceCueStyle = null,
    FighterStanceService? fighterStance = null,
    WarmUpDrawService? warmUpDraw = null,
    WarmUpExplanationService? warmUpExplanation = null,
    FeedbackAdaptationService? adaptation = null,
    IAppTaskRemovalPort? appTaskRemoval = null)
{
    private readonly object _taskRemovalGate = new();
    private int _taskRemovalSubscribers;

    /// <summary>Raised after every state or position change of the run (see <see cref="ActiveWorkoutRegistry.SnapshotChanged"/>).</summary>
    public event EventHandler<WorkoutExecutionSnapshot>? SnapshotChanged
    {
        add => registry.SnapshotChanged += value;
        remove => registry.SnapshotChanged -= value;
    }

    /// <summary>State of the current (or last) run; null before the first start.</summary>
    public WorkoutExecutionSnapshot? Snapshot => registry.Snapshot;

    /// <summary>
    /// Runs the workout and completes when it reaches Completed or Interrupted. Cancelling <paramref name="cancellationToken"/>
    /// interrupts it (the returned task still completes normally with an Interrupted summary; the last checkpoint is kept).
    /// </summary>
    /// <exception cref="InvalidOperationException">The previous workout has not completely finished.</exception>
    /// <exception cref="ArgumentException">The checkpoint belongs to another plan or does not fit this plan.</exception>
    public Task<WorkoutRunSummary> Handle(StartWorkoutCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentNullException.ThrowIfNull(command.Plan);
        ValidateResume(command);
        SubscribeToTaskRemoval();
        Task<WorkoutRunSummary> run;
        try
        {
            run = registry.Begin(publish => new WorkoutRun(command.Plan, command.ResumeFrom, audio, history, checkpoints, audioSession, timeProvider, voiceCueStyle?.Handle(new GetVoiceCueStyleQuery()) ?? TechniqueCueStyle.Names, fighterStance?.Handle(new GetFighterStanceQuery()) ?? FighterStance.Orthodox, publish, () => warmUpDraw?.Handle(new AdvanceWarmUpDrawCommand()), warmUpExplanation?.Handle(new GetWarmUpExplanationQuery()) ?? false, adaptation is null ? null : StartingPaceAsync, cancellationToken));
        }
        catch
        {
            UnsubscribeFromTaskRemoval();
            throw;
        }

        return ReleaseTaskRemovalSubscriptionWhenDoneAsync(run);
    }

    private void SubscribeToTaskRemoval()
    {
        if (appTaskRemoval is null)
        {
            return;
        }

        lock (_taskRemovalGate)
        {
            if (_taskRemovalSubscribers++ == 0)
            {
                appTaskRemoval.TaskRemoved += OnTaskRemoved;
            }
        }
    }

    private async Task<WorkoutRunSummary> ReleaseTaskRemovalSubscriptionWhenDoneAsync(Task<WorkoutRunSummary> run)
    {
        try
        {
            return await run.ConfigureAwait(false);
        }
        finally
        {
            UnsubscribeFromTaskRemoval();
        }
    }

    private void UnsubscribeFromTaskRemoval()
    {
        if (appTaskRemoval is null)
        {
            return;
        }

        lock (_taskRemovalGate)
        {
            if (--_taskRemovalSubscribers == 0)
            {
                appTaskRemoval.TaskRemoved -= OnTaskRemoved;
            }
        }
    }

    private void OnTaskRemoved(object? sender, EventArgs args) => registry.InterruptCurrent();

    private async Task<int> StartingPaceAsync(CancellationToken cancellationToken) =>
        (await adaptation!.Handle(new GetAdaptationProfileQuery(), cancellationToken).ConfigureAwait(false)).PacePercent;

    private static void ValidateResume(StartWorkoutCommand command)
    {
        var resume = command.ResumeFrom;
        if (resume is null)
        {
            return;
        }

        var blocks = PureWorkoutTimeline.Blocks(command.Plan);
        if (resume.WorkoutPlanId != command.Plan.Id)
        {
            throw new ArgumentException("The checkpoint belongs to a different workout plan.", nameof(command));
        }

        if (resume.BlockIndex >= blocks.Count || resume.TrainingElapsed < resume.ElapsedInSegment || !FitsBlock(resume, blocks[resume.BlockIndex]))
        {
            throw new ArgumentException("The checkpoint does not fit the workout plan.", nameof(command));
        }
    }

    private static bool FitsBlock(WorkoutCheckpoint resume, WorkoutBlock block)
    {
        if (resume.State == WorkoutExecutionState.Preparing)
        {
            return false;
        }

        if (resume.State == WorkoutExecutionState.Resting)
        {
            return block.RestAfter > TimeSpan.Zero && resume.ElapsedInSegment <= block.RestAfter;
        }

        var drills = block.Round.Drills;
        // A warm-up or cool-down runs past its planned length when its announcements overrun.
        return (block.Kind is WorkoutBlockKind.WarmUp or WorkoutBlockKind.CoolDown || resume.ElapsedInSegment <= block.Round.Duration)
            && resume.DrillIndex <= drills.Length
            && (resume.DrillIndex == drills.Length ? resume.ElapsedInDrill == TimeSpan.Zero : resume.ElapsedInDrill <= drills[resume.DrillIndex].Duration);
    }
}
