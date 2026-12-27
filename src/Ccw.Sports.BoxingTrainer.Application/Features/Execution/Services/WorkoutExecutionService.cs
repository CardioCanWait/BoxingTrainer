using Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;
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
/// so nothing is spoken before the user is ready). The technique cue style (names or numbers, from <see cref="VoiceCueStyleService"/>; names when the head provides none) is read when the run starts and can be switched while it runs through <see cref="WorkoutCueStyleService"/>. The user's stance (from <see cref="FighterStanceService"/>; orthodox when the head provides none) is read when the run starts and kept for the whole run. Whether the warm-up explains the workout (<see cref="WarmUpExplanationService"/>; never when the head provides none) and the added pause between spoken commands (<see cref="CommandSpacingService"/>; 250 ms when the head provides none) are read at the start, as is the combination performance-time multiplier (<see cref="PerformanceTimeService"/>; 100% when the head provides none); voice speed defaults to <see cref="PureVoiceSpeed.DefaultPercent"/> when its setting is missing. <see cref="WorkoutSettingsRefreshService"/> applies later changes. A run that is completed or stopped for good moves <see cref="WarmUpDrawService"/> on, so the next workout gets another warm-up. While a run lasts it holds the platform's <see cref="IAudioSessionPort"/> session, when the head provides one, so speech continues with the screen locked. The run itself (training clock, spoken commands through
/// <see cref="AudioInstructionService"/>, state machine, history recording, checkpointing) is an internal object registered in the
/// <see cref="ActiveWorkoutRegistry"/>; the live controls (pause, resume, pace, skip, the two-step stop) live in
/// <see cref="WorkoutControlService"/> and checkpoint lookup in <see cref="WorkoutRecoveryService"/>. The registry listens for explicit task removal when its optional
/// <see cref="IAppTaskRemovalPort"/> is present and interrupts only its active run, preserving the checkpoint while leaving
/// ordinary background coaching alone. All time comes from <see cref="TimeProvider"/>, so tests drive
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
    CommandSpacingService? commandSpacing = null,
    VoiceSpeedService? voiceSpeed = null,
    PerformanceTimeService? performanceTime = null)
{
    /// <summary>Raised after every state or position change of the run (see <see cref="ActiveWorkoutRegistry.SnapshotChanged"/>).</summary>
    public event EventHandler<WorkoutExecutionSnapshot>? SnapshotChanged
    {
        add => registry.SnapshotChanged += value;
        remove => registry.SnapshotChanged -= value;
    }

    /// <summary>State of the current (or last) run; null before the first start.</summary>
    public WorkoutExecutionSnapshot? Snapshot => registry.Snapshot;

    /// <summary>Whether the current run is still executing, including its closing announcement and audio cleanup.</summary>
    public bool IsRunning => registry.IsRunning;

    /// <summary>Sets the current run's exact pace when the Settings slider is changed.</summary>
    public bool Handle(SetWorkoutPaceCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        if (command.PacePercent < Ccw.Sports.BoxingTrainer.Domain.UserData.PaceAdjustment.MinPacePercent)
        {
            return false;
        }

        return registry.Current?.SetPace(command.PacePercent) ?? false;
    }

    /// <summary>Updates the live pace while the Settings slider moves without writing intermediate workout adjustments.</summary>
    public bool Handle(PreviewWorkoutPaceCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        if (command.PacePercent < Ccw.Sports.BoxingTrainer.Domain.UserData.PaceAdjustment.MinPacePercent)
        {
            return false;
        }

        return registry.Current?.PreviewPace(command.PacePercent) ?? false;
    }

    /// <summary>The history entry being recorded by the current run, if a run is active.</summary>
    public string? ActiveHistoryEntryId => registry.ActiveHistoryEntryId;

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
        return registry.Begin(publish => new WorkoutRun(command.Plan, command.ResumeFrom, audio, history, checkpoints, audioSession, timeProvider, voiceCueStyle?.Handle(new GetVoiceCueStyleQuery()) ?? TechniqueCueStyle.Names, fighterStance?.Handle(new GetFighterStanceQuery()) ?? FighterStance.Orthodox, publish, () => warmUpDraw?.Handle(new AdvanceWarmUpDrawCommand()), warmUpExplanation?.Handle(new GetWarmUpExplanationQuery()) ?? false, TimeSpan.FromMilliseconds(commandSpacing?.Handle(new GetCommandSpacingQuery()) ?? PureCommandSpacing.DefaultMilliseconds), voiceSpeed?.Handle(new GetVoiceSpeedQuery()) ?? PureVoiceSpeed.DefaultPercent, adaptation is null ? null : StartingPaceAsync, performanceTime?.Handle(new GetPerformanceTimeMultiplierQuery()) ?? PerformanceTimeMultiplier.DefaultPercent, cancellationToken));
    }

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
