using Ccw.Sports.BoxingTrainer.Application.Features.Audio;
using Ccw.Sports.BoxingTrainer.Application.Features.Audio.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Audio.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Audio.Services;
using Ccw.Sports.BoxingTrainer.Domain.Audio;
using Ccw.Sports.BoxingTrainer.Domain.Execution;
using Ccw.Sports.BoxingTrainer.Domain.Generation;
using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Domain.UserData;
using System.Runtime.ExceptionServices;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Execution;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Workouts;

namespace Ccw.Sports.BoxingTrainer.Application.Features.Execution.Infrastructure;

/// <summary>
/// One execution of a <see cref="WorkoutPlan"/>. It walks the blocks of the plan on a <see cref="TrainingClock"/>: the
/// round length is fixed on that clock, drills run inside it, spoken commands go through <see cref="AudioInstructionService"/>
/// one cue at a time with the user's saved added pause between commands, and the exercise countdown of a drill with an opening announcement starts only when that announcement
/// has finished. A changed called combination is preceded by its app-owned transition effect; the first combination and repeated calls of the same technique sequence have no effect. A combination is
/// spoken once and followed by its time to perform, measured from the end of the real speech and scaled by the pace; it
/// is started only when it can be finished before the round's finisher (or end), and a finisher starts exactly its own length before the end, repeating while
/// a whole call fits; while a call is being said the snapshot names the move. Every line is spoken in the tone <see cref="PureCoachTone"/> gives it for the part of the training that is running. Exercises of thirty or twenty seconds are announced and counted down. A round exercise is started only when it gets all its time, and the calls of a round leave room for the exercises still to come. Every warm-up and cool-down exercise has a fixed slot of its own length in the block: its announcement is spoken inside it and its time calls count to the end of the slot, so the block lasts exactly its planned length. Rounds of called combinations also get time calls at fixed points (spoken as soon as the voice is free, and before a call that would
/// start just ahead of them) and scheduled time calls; an exercise leaves out a countdown call that the round makes itself before the exercise is over. While the explanation switch is on, a warm-up exercise of a workout that calls combinations carries up to two parts of the talk about how the workout works (<see cref="WarmUpExplanation"/>) and ends with "almost there" instead of its time calls. Every rest is announced, with rotating wordings. A series of Slower or Faster taps is confirmed out loud once. Pausing stops the clock and cuts speech off; waiting code sleeps on the injected <see cref="TimeProvider"/>.
/// Disabling explanation cancels its current part; re-enabling takes effect at the next warm-up exercise. The configured coach voice speed scales commands with
/// pace, while other spoken cues use ten percentage points less with a 100% minimum. Waiting code wakes on every state change so it can re-evaluate. Every state change goes through
/// <see cref="PureExecutionStateMachine"/>. Owned by <c>WorkoutExecutionService</c>, which creates one per started workout;
/// run state is guarded by the run lock, and the warm-up explanation cursor guards its own state.
/// </summary>
internal sealed class WorkoutRun
{
    private readonly WorkoutPlan _plan;
    private readonly AudioInstructionService _audio;
    private readonly TimeProvider _time;
    private readonly CancellationTokenSource _cts;
    private readonly CancellationToken _ct;
    private readonly IWorkoutHistoryPort _history;
    private readonly IWorkoutCheckpointPort _checkpoints;
    private readonly IAudioSessionPort? _session;
    private readonly WorkoutCheckpoint? _resume;
    private readonly SemaphoreSlim _checkpointGate = new(1, 1);
    private readonly Action<WorkoutExecutionSnapshot> _publish;
    private readonly object _gate = new();
    private readonly TrainingClock _clock;
    private readonly List<PaceAdjustment> _adjustments = [];

    private WorkoutExecutionState _state = WorkoutExecutionState.Preparing;
    private WorkoutExecutionState? _pausedFrom;
    private TaskCompletionSource _wake = NewSignal();
    private TaskCompletionSource _resumed = NewSignal();
    private int _pauseCount;
    private int _blockIndex = -1;
    private WorkoutBlockKind? _blockKind;
    private int _drillIndex = -1;
    private int _drillCount;
    private bool _pastDrills;
    private TimeSpan? _countdownOrigin;
    private TimeSpan _segmentStart;
    private TimeSpan _segmentEnd;
    // Whether the segment above is a rest. Changes together with it, unlike the state, which turns a moment before or after.
    private bool _segmentIsRest;
    private int _pacePercent = PurePaceLadder.NominalPercent;
    private bool _pacePreviewed;
    private readonly Func<CancellationToken, Task<int>>? _startingPace;
    private (PaceDirection Direction, TimeSpan At)? _lastPaceTap;
    private PaceConfirmation? _paceConfirmation;
    private bool _stopRequested;
    private bool _pausedByStopRequest;
    private bool _stopConfirmed;
    private bool _endedBeforeHalf;
    private bool _skipRequested;
    // While a round repeats its calls: the drill it will carry on with, which a checkpoint records so that a recovered round does not repeat exercises.
    private int? _repeatingBefore;
    private string? _recordedEntryId;
    private readonly string _historyEntryId;
    private bool _drillRunning;
    private int _spokenMove = -1;
    private int _calledMoves;
    private IReadOnlyList<TechniqueCall>? _lastAnnouncedCombination;
    private TechniqueCueStyle _cueStyle;
    private readonly FighterStance _stance;
    private readonly Action _workoutOver;
    private readonly WarmUpExplanation _explanation;
    private CancellationTokenSource? _warmUpExplanationPlayback;
    private TimeSpan _commandSpacing;
    private int _voiceSpeedPercent;
    private int _performanceTimeMultiplierPercent;
    private const int PartsPerExercise = 2;
    private static readonly TimeSpan BeforeFirstPart = TimeSpan.FromSeconds(1.5);
    private static readonly TimeSpan BetweenParts = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan AlmostThereLeft = TimeSpan.FromSeconds(5);
    // A part ends before "almost there" is due, with a breath in between.
    private static readonly TimeSpan ExplanationTail = TimeSpan.FromSeconds(5.5);
    private static readonly TimeSpan CheckpointInterval = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan PaceSeriesPause = TimeSpan.FromSeconds(3);

    private static readonly TimeSpan ExerciseWithCountdown = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan ShortExerciseWithCountdown = TimeSpan.FromSeconds(20);
    // Kept free on top of an exercise's own time, so that a late clock tick or the gap between two cues does not cost the exercise its place.
    private static readonly TimeSpan ExerciseSlack = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan ImminentMark = TimeSpan.FromMilliseconds(1800);
    private static readonly TimeSpan MarkLateness = TimeSpan.FromSeconds(4);
    private static readonly TimeSpan MarkClearance = TimeSpan.FromSeconds(6);

    private readonly GenerationRandom _calmHintRandom;
    private readonly GenerationRandom _roundCueRandom;
    private PendingMark? _pendingMark;
    private IReadOnlyList<PendingMark> _segmentMarks = [];

    private bool _checkpointsClosed;
    private long _lastCheckpointTimestamp;

    public WorkoutRun(
        WorkoutPlan plan,
        WorkoutCheckpoint? resumeFrom,
        AudioInstructionService audio,
        IWorkoutHistoryPort history,
        IWorkoutCheckpointPort checkpoints,
        IAudioSessionPort? session,
        TimeProvider time,
        TechniqueCueStyle cueStyle,
        FighterStance stance,
        Action<WorkoutExecutionSnapshot> publish,
        Action workoutOver,
        bool explainWarmUp,
        TimeSpan commandSpacing,
        int voiceSpeedPercent,
        Func<CancellationToken, Task<int>>? startingPace,
        int performanceTimeMultiplierPercent,
        CancellationToken cancellationToken)
    {
        _performanceTimeMultiplierPercent = PerformanceTimeMultiplier.NormalizePercent(performanceTimeMultiplierPercent);
        _startingPace = startingPace;
        _workoutOver = workoutOver;
        _cueStyle = cueStyle;
        _stance = stance;
        _commandSpacing = commandSpacing;
        _voiceSpeedPercent = voiceSpeedPercent;
        _explanation = WarmUpExplanation.For(plan, explainWarmUp, cueStyle, stance);
        _plan = plan;
        _historyEntryId = resumeFrom?.HistoryEntryId ?? Guid.NewGuid().ToString("N");
        _calmHintRandom = new GenerationRandom(plan.RandomSeed ?? 0).Fork("coach");
        _roundCueRandom = new GenerationRandom(unchecked((int)time.GetUtcNow().Ticks)).Fork("round-cues");
        _resume = resumeFrom;
        _audio = audio;
        _history = history;
        _checkpoints = checkpoints;
        _session = session;
        _time = time;
        _publish = publish;
        _cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        _ct = _cts.Token;
        _clock = new TrainingClock(time, resumeFrom?.TrainingElapsed ?? TimeSpan.Zero);
        if (resumeFrom is not null)
        {
            _pacePercent = resumeFrom.PacePercent;
            _adjustments.AddRange(resumeFrom.PaceAdjustments);

            // A recovered workout waits for the user: it starts paused out of the lead-in.
            _state = WorkoutExecutionState.Paused;
            _pausedFrom = WorkoutExecutionState.Preparing;
            _pauseCount = 1;
            _resumed = NewSignal();
        }
    }

    /// <summary>The history entry associated with this run's immutable started-plan snapshot.</summary>
    internal string HistoryEntryId => _historyEntryId;

    /// <summary>True once the workout completed or was ended early.</summary>
    public bool IsOver
    {
        get
        {
            lock (_gate)
            {
                return _state is WorkoutExecutionState.Completed or WorkoutExecutionState.Interrupted;
            }
        }
    }

    /// <summary>How techniques are called from the next command on.</summary>
    public TechniqueCueStyle CueStyle
    {
        get
        {
            lock (_gate)
            {
                return _cueStyle;
            }
        }
    }

    /// <summary>The extra silence between spoken commands from the next command on.</summary>
    public TimeSpan CommandSpacing
    {
        get
        {
            lock (_gate)
            {
                return _commandSpacing;
            }
        }
    }

    /// <summary>The configured coach voice speed in percent; commands also apply pace scaling, and other cues use ten points less with a 100% minimum.</summary>
    public int VoiceSpeedPercent
    {
        get
        {
            lock (_gate)
            {
                return _voiceSpeedPercent;
            }
        }
    }

    /// <summary>Changes command spacing and configured coach voice speed. Commands also apply pace scaling; other cues use ten points less with a 100% minimum. The spoken command finishes as it started.</summary>
    public void SetVoiceSettings(TimeSpan commandSpacing, int voiceSpeedPercent)
    {
        lock (_gate)
        {
            _commandSpacing = commandSpacing;
            _voiceSpeedPercent = voiceSpeedPercent;
            // A changed spacing moves the time the next command is due.
            SignalWake();
        }
    }

    /// <summary>Changes whether the warm-up explanation is spoken. Disabling cancels its current part; re-enabling takes effect at the next warm-up exercise.</summary>
    public void SetWarmUpExplanation(bool enabled)
    {
        lock (_gate)
        {
            _explanation.SetEnabled(enabled);
            SignalWake();
            if (!enabled)
            {
                _warmUpExplanationPlayback?.Cancel();
            }
        }
    }

    /// <summary>The performance-time multiplier applied to strike-specific timing estimates from the next combination onward.</summary>
    public int PerformanceTimeMultiplierPercent
    {
        get
        {
            lock (_gate)
            {
                return _performanceTimeMultiplierPercent;
            }
        }
    }

    /// <summary>Changes the performance-time multiplier from the next combination onward.</summary>
    public void SetPerformanceTimeMultiplier(int multiplierPercent)
    {
        lock (_gate)
        {
            _performanceTimeMultiplierPercent = PerformanceTimeMultiplier.NormalizePercent(multiplierPercent);
        }
    }

    /// <summary>
    /// The time to perform the called combination, calculated from its typed strike estimates and scaled by the same pace used for command spacing and speech.
    /// Announcement gaps do not extend this performance interval.
    /// </summary>
    private TimeSpan CallWait(DrillPlan drill, TimeSpan perform, int pace)
    {
        var techniques = new List<TechniqueDefinition>(drill.Techniques.Length);
        foreach (var call in drill.Techniques)
        {
            if (!TechniqueCatalog.Default.TryGet(call.TechniqueId, out var technique))
            {
                var legacy = TimeSpan.FromMilliseconds(perform.TotalMilliseconds * PerformanceTimeMultiplierPercent / 100d);
                return PureCommandSchedule.CombinationPerformWait(legacy, pace, drill.Focus);
            }

            techniques.Add(technique);
        }

        if (techniques.Count > 0)
        {
            var strikeWait = PureCommandSchedule.CombinationPerformWait(techniques, _plan.SkillLevel, PerformanceTimeMultiplierPercent, pace, drill.Focus);
            var isFirstFinisherCall = perform > drill.PerformTime!.Value;
            if (drill.Focus != WorkoutObjective.SpeedAndPower && !isFirstFinisherCall)
            {
                return strikeWait;
            }

            // Power plans carry an explicit recovery floor, and the first finisher call carries its intensity-adjusted first-call interval.
            // Keep those established floors while still applying the user's multiplier and pace exactly once.
            var legacyFloor = TimeSpan.FromMilliseconds(perform.TotalMilliseconds * PerformanceTimeMultiplierPercent / 100d);
            var scaledFloor = PureCommandSchedule.ScaledInterval(legacyFloor, pace);
            var cap = drill.Focus == WorkoutObjective.SpeedAndPower
                ? PureCommandSchedule.LongestPowerSilence
                : PureCommandSchedule.LongestCombinationSilence;
            if (scaledFloor > cap)
            {
                scaledFloor = cap;
            }

            return scaledFloor > strikeWait ? scaledFloor : strikeWait;
        }

        var adjusted = TimeSpan.FromMilliseconds(perform.TotalMilliseconds * PerformanceTimeMultiplierPercent / 100d);
        return PureCommandSchedule.CombinationPerformWait(adjusted, pace, drill.Focus);
    }

    private TimeSpan SpacingAt(int pace) =>
        TimeSpan.FromMilliseconds(PurePaceLadder.PauseMilliseconds(CommandSpacing.TotalMilliseconds, pace));

    private double CommandSpeed(int pace) => PureSpeechSpeed.Commands(pace, VoiceSpeedPercent);

    /// <summary>Changes how techniques are called; the command being spoken finishes as it started.</summary>
    public void SetCueStyle(TechniqueCueStyle cueStyle)
    {
        WorkoutExecutionSnapshot snapshot;
        lock (_gate)
        {
            _cueStyle = cueStyle;
            snapshot = BuildSnapshot();
        }

        _publish(snapshot);
    }

    /// <summary>Current view of the run.</summary>
    public WorkoutExecutionSnapshot Snapshot()
    {
        lock (_gate)
        {
            return BuildSnapshot();
        }
    }

    /// <summary>Requests interruption while preserving the latest checkpoint for an explicit later resume.</summary>
    public void Interrupt()
    {
        lock (_gate)
        {
            if (!_stopConfirmed && !PureExecutionStateMachine.IsTerminal(_state))
            {
                _clock.Stop();
            }
        }

        try
        {
            _cts.Cancel();
        }
        catch (ObjectDisposedException)
        {
            // Task removal can race with the run's completion and token disposal.
        }
    }

    /// <summary>Pauses; false when the state does not allow it.</summary>
    public bool Pause()
    {
        WorkoutExecutionSnapshot snapshot;
        lock (_gate)
        {
            if (!PauseLocked())
            {
                return false;
            }

            snapshot = BuildSnapshot();
        }

        _publish(snapshot);
        _ = SaveCheckpointAsync(force: true);
        return true;
    }

    /// <summary>Resumes; false when not paused. A resume also withdraws a pending stop request.</summary>
    public bool Resume()
    {
        WorkoutExecutionSnapshot snapshot;
        lock (_gate)
        {
            if (!ResumeLocked())
            {
                return false;
            }

            _stopRequested = false;
            _pausedByStopRequest = false;
            snapshot = BuildSnapshot();
        }

        _publish(snapshot);
        _ = SaveCheckpointAsync(force: true);
        return true;
    }

    /// <summary>Moves the pace one step; returns the new pace, or null when the state does not allow it or the ladder end was reached.</summary>
    public int? AdjustPace(PaceDirection direction)
    {
        WorkoutExecutionSnapshot snapshot;
        bool announce;
        lock (_gate)
        {
            if (_state is not (WorkoutExecutionState.Active or WorkoutExecutionState.Resting)
                || !PurePaceLadder.TryStep(_pacePercent, direction, out var pace))
            {
                return null;
            }

            _pacePercent = pace;
            var now = _clock.Elapsed;
            _adjustments.Add(new PaceAdjustment(now, pace));
            // Taps in one direction that follow closely are one series, confirmed once. A confirmation still waiting for the voice also covers later taps.
            var confirmationWaiting = _paceConfirmation is { IsWaiting: true };
            announce = _lastPaceTap is not { } last || last.Direction != direction || (!confirmationWaiting && now - last.At > PaceSeriesPause);
            _lastPaceTap = (direction, now);
            SignalWake();
            snapshot = BuildSnapshot();
        }

        _publish(snapshot);

        if (announce)
        {
            // Confirms the button press out loud; High priority puts it ahead of the waiting commands, while the command being spoken still finishes.
            var confirmation = new PaceConfirmation();
            confirmation.Speech = Enqueue(Toned([PureAudioVocabulary.ForFeedback(direction == PaceDirection.Slower ? AudioFeedbackCue.SlowingDown : AudioFeedbackCue.SpeedingUp)]), AudioCuePriority.High, null,
                fragmentStarted: _ => confirmation.Started = true);
            lock (_gate)
            {
                _paceConfirmation = confirmation;
            }
        }

        return snapshot.PacePercent;
    }

    /// <summary>Sets the exact pace from the Settings slider while the run is active or paused and publishes the updated snapshot.</summary>
    public bool SetPace(int pacePercent)
    {
        WorkoutExecutionSnapshot snapshot;
        lock (_gate)
        {
            if (_state is not (WorkoutExecutionState.Active or WorkoutExecutionState.Resting or WorkoutExecutionState.Paused))
            {
                return false;
            }

            if (_pacePercent == pacePercent && !_pacePreviewed)
            {
                return true;
            }

            _pacePercent = pacePercent;
            _pacePreviewed = false;
            _adjustments.Add(new PaceAdjustment(_clock.Elapsed, pacePercent));
            SignalWake();
            snapshot = BuildSnapshot();
        }

        _publish(snapshot);
        _ = SaveCheckpointAsync(force: true);
        return true;
    }

    /// <summary>Updates the live pace during a Settings slider gesture without recording or checkpointing intermediate positions.</summary>
    public bool PreviewPace(int pacePercent)
    {
        WorkoutExecutionSnapshot snapshot;
        lock (_gate)
        {
            if (_state is not (WorkoutExecutionState.Active or WorkoutExecutionState.Resting or WorkoutExecutionState.Paused))
            {
                return false;
            }

            if (_pacePercent == pacePercent)
            {
                return true;
            }

            _pacePercent = pacePercent;
            _pacePreviewed = true;
            SignalWake();
            snapshot = BuildSnapshot();
        }

        _publish(snapshot);
        return true;
    }

    /// <summary>
    /// Ends the warm-up, round, rest or cool-down being run, including its remaining time; false when none is running, it is being skipped already, or the run
    /// is just turning into or out of a rest, when the skip would hit the part that already ended.
    /// </summary>
    public bool SkipSegment()
    {
        WorkoutExecutionSnapshot snapshot;
        lock (_gate)
        {
            if (_state is not (WorkoutExecutionState.Active or WorkoutExecutionState.Resting) || _blockKind is null || _skipRequested
                || _segmentIsRest != (_state == WorkoutExecutionState.Resting))
            {
                return false;
            }

            _skipRequested = true;
            _spokenMove = -1;
            SignalWake();
            _audio.Handle(new CancelPendingAudioCommand(StopCurrent: true));
            snapshot = BuildSnapshot();
        }

        _publish(snapshot);
        return true;
    }

    /// <summary>Pauses (if running) and flags the stop as awaiting confirmation; false when the workout is over or a request is already pending.</summary>
    public bool RequestStop()
    {
        WorkoutExecutionSnapshot snapshot;
        lock (_gate)
        {
            if (PureExecutionStateMachine.IsTerminal(_state) || _stopRequested)
            {
                return false;
            }

            _pausedByStopRequest = PauseLocked();
            _stopRequested = true;
            snapshot = BuildSnapshot();
        }

        _publish(snapshot);
        _ = SaveCheckpointAsync(force: true);
        return true;
    }

    /// <summary>Withdraws a pending stop request, resuming if the request had paused the workout; false without a request.</summary>
    public bool CancelStop()
    {
        WorkoutExecutionSnapshot snapshot;
        lock (_gate)
        {
            if (!_stopRequested)
            {
                return false;
            }

            _stopRequested = false;
            if (_pausedByStopRequest)
            {
                ResumeLocked();
            }

            _pausedByStopRequest = false;
            snapshot = BuildSnapshot();
        }

        _publish(snapshot);
        _ = SaveCheckpointAsync(force: true);
        return true;
    }

    /// <summary>Ends the workout early after a stop request; false without a request.</summary>
    public bool ConfirmStop()
    {
        WorkoutExecutionSnapshot snapshot;
        lock (_gate)
        {
            if (!_stopRequested || !PureExecutionStateMachine.TryApply(_state, ExecutionTrigger.Interrupt, null, out var next))
            {
                return false;
            }

            _stopConfirmed = true;
            _endedBeforeHalf = PureWorkoutTimeline.IsBeforeHalf(_plan, PlanPosition());
            _state = next;
            _pausedFrom = null;
            _stopRequested = false;
            _clock.Stop();
            snapshot = BuildSnapshot();
        }

        _publish(snapshot);
        try
        {
            _cts.Cancel();
        }
        catch (ObjectDisposedException)
        {
            // The run had already finished and released its token source; there is nothing left to cancel.
        }

        return true;
    }

    /// <summary>How far into the planned time the run is, a skip that was just accepted included; call while holding the lock.</summary>
    private TimeSpan PlanPosition()
    {
        var blocks = PureWorkoutTimeline.Blocks(_plan);
        if (_blockIndex < 0)
        {
            // Before the first block: nothing has passed, unless a recovered run is ended before it went on from where it was left.
            return _resume is null ? TimeSpan.Zero : PureWorkoutTimeline.Position(blocks, _resume.BlockIndex, _resume.State == WorkoutExecutionState.Resting, _resume.ElapsedInSegment);
        }

        // A skipped segment is passed whole, though the engine may not have moved on from it yet.
        return PureWorkoutTimeline.Position(blocks, _blockIndex, _segmentIsRest, _skipRequested ? TimeSpan.MaxValue : _clock.Elapsed - _segmentStart);
    }

    private bool PauseLocked()
    {
        var previous = _state;
        if (!PureExecutionStateMachine.TryApply(_state, ExecutionTrigger.Pause, null, out var next))
        {
            return false;
        }

        _state = next;
        _pausedFrom = previous;
        _pauseCount++;
        _spokenMove = -1;
        _clock.Stop();
        _resumed = NewSignal();
        SignalWake();

        // Inside the lock: a cue can only be queued while not paused (see Enqueue), so no cue can slip in between the state change and the cut-off,
        // and a resume cannot run before the cut-off and have it stop audio after the workout went on.
        _audio.Handle(new CancelPendingAudioCommand(StopCurrent: true));
        return true;
    }

    private bool ResumeLocked()
    {
        if (!PureExecutionStateMachine.TryApply(_state, ExecutionTrigger.Resume, _pausedFrom, out var next))
        {
            return false;
        }

        _state = next;
        _pausedFrom = null;
        if (next != WorkoutExecutionState.Preparing)
        {
            _clock.Start();
        }

        // A voice sample can play on the shared queue while this run is paused in settings. Cancel it before waking the run's continuations.
        _audio.Handle(new CancelPendingAudioCommand(StopCurrent: true));
        _resumed.TrySetResult();
        SignalWake();
        return true;
    }

    /// <summary>Runs the whole workout and returns how it ended.</summary>
    public async Task<WorkoutRunSummary> ExecuteAsync()
    {
        Exception? runFailure = null;
        try
        {
            await RecordHistoryAsync(isFinalized: false, required: true);
        }
        catch
        {
            _cts.Dispose();
            throw;
        }

        try
        {
            await BeginSessionAsync();
            await TakeStartingPaceAsync();
            _publish(Snapshot());
            await SpeakAndWaitAsync(Toned([PureAudioVocabulary.ForTransition(AudioTransitionCue.GetReady)]), AudioCuePriority.High);
            Transition(ExecutionTrigger.Begin, startClock: true);

            var blocks = PureWorkoutTimeline.Blocks(_plan);
            for (var i = _resume?.BlockIndex ?? 0; i < blocks.Count; i++)
            {
                await RunBlockAsync(blocks[i], isLast: i == blocks.Count - 1, Upcoming(blocks, i + 1), resumePoint: i == _resume?.BlockIndex ? _resume : null);
            }

            Transition(ExecutionTrigger.Finish, stopClock: true);
            await SpeakAndWaitAsync(Toned([PureAudioVocabulary.ForTransition(AudioTransitionCue.WorkoutComplete)]), AudioCuePriority.High);
        }
        catch (OperationCanceledException) when (_ct.IsCancellationRequested)
        {
            try
            {
                await InterruptAsync();
            }
            catch (Exception exception)
            {
                runFailure = exception;
            }
        }
        catch (Exception exception)
        {
            runFailure = exception;
            try
            {
                await InterruptAsync();
            }
            catch (Exception)
            {
                // Preserve the workout failure; history and session cleanup still run below.
            }
        }
        finally
        {
            try
            {
                _audio.Handle(new CancelPendingAudioCommand(StopCurrent: false));
            }
            catch (Exception exception)
            {
                runFailure ??= exception;
            }

            await EndSessionAsync();
        }

        bool completed;
        bool confirmedStop;
        lock (_gate)
        {
            completed = _state == WorkoutExecutionState.Completed;
            confirmedStop = _stopConfirmed;
        }

        // The plan is recorded at start. Finalizing updates that same entry, including an unconfirmed interruption, while preserving its checkpoint for recovery.
        var outcome = HistoryOutcome.Failed;
        try
        {
            try
            {
                outcome = await RecordHistoryAsync();
            }
            catch (Exception exception)
            {
                runFailure ??= exception;
            }

            try
            {
                await CloseCheckpointsAsync(clear: runFailure is null && (completed || confirmedStop) && outcome == HistoryOutcome.Recorded);
            }
            catch (Exception exception)
            {
                runFailure ??= exception;
            }
        }
        finally
        {
            _cts.Dispose();
        }

        if (runFailure is not null)
        {
            ExceptionDispatchInfo.Capture(runFailure).Throw();
        }

        lock (_gate)
        {
            return new WorkoutRunSummary(_plan.Id, _state, _clock.Elapsed, [.. _adjustments], outcome == HistoryOutcome.Recorded, outcome == HistoryOutcome.Recorded ? _recordedEntryId : null, _endedBeforeHalf);
        }
    }

    /// <summary>A new workout starts at the pace the post-workout answers settled on; a continued one keeps the pace of its checkpoint.</summary>
    private async Task TakeStartingPaceAsync()
    {
        if (_resume is not null || _startingPace is null)
        {
            return;
        }

        var pace = await _startingPace(_ct);
        lock (_gate)
        {
            _pacePercent = pace;
        }
    }

    /// <summary>Asks the platform to keep the app able to speak in the background. A refusal only costs that guarantee (the player works without a session), so the workout carries on.</summary>
    private async Task BeginSessionAsync()
    {
        try
        {
            if (_session is not null)
            {
                await _session.BeginAsync(_ct);
            }
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Documented on IAudioSessionPort: playback still works in the foreground without a session.
        }
    }

    /// <summary>Releases the platform audio session (and with it audio focus); it must run even when the run was cancelled, hence no token.</summary>
    private async Task EndSessionAsync()
    {
        try
        {
            if (_session is not null)
            {
                await _session.EndAsync(CancellationToken.None);
            }
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Nothing left to release if the platform refuses; the run is over either way.
        }
    }

    private async Task InterruptAsync()
    {
        bool confirmed;
        bool terminal;
        lock (_gate)
        {
            confirmed = _stopConfirmed;
            terminal = PureExecutionStateMachine.IsTerminal(_state);
            if (!confirmed && !terminal)
            {
                _clock.Stop();
            }
        }

        if (!confirmed)
        {
            await SaveCheckpointAsync(force: true);
        }

        if (!terminal)
        {
            Transition(ExecutionTrigger.Interrupt, stopClock: true);
        }
    }

    private async Task CloseCheckpointsAsync(bool clear)
    {
        await _checkpointGate.WaitAsync();
        try
        {
            lock (_gate)
            {
                _checkpointsClosed = true;
            }

            if (clear)
            {
                MoveToTheNextWarmUp();
                await _checkpoints.ClearAsync(CancellationToken.None);
            }
        }
        catch (UserDataStoreException)
        {
            // A stale checkpoint is harmless: the next start overwrites or discards it.
        }
        finally
        {
            _checkpointGate.Release();
        }
    }

    private void MoveToTheNextWarmUp()
    {
        try
        {
            _workoutOver();
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // The settings store could not be written: the next workout repeats this warm-up, which is harmless, while the finished one must still be closed.
        }
    }

    private enum HistoryOutcome
    {
        Recorded,
        Failed,
    }

    private async Task<HistoryOutcome> RecordHistoryAsync(bool isFinalized = true, bool required = false)
    {
        WorkoutHistoryEntry entry;
        lock (_gate)
        {
            try
            {
                entry = new WorkoutHistoryEntry(
                    _historyEntryId,
                    _time.GetUtcNow(),
                    _plan.Sport,
                    _plan.Objective,
                    _clock.Elapsed > TimeSpan.Zero ? _clock.Elapsed : TimeSpan.FromMilliseconds(1),
                    _state == WorkoutExecutionState.Completed ? WorkoutCompletionStatus.Completed : WorkoutCompletionStatus.EndedEarly,
                    _adjustments,
                    PureOptionalBlocks.SourceId(_plan.Id),
                    _pacePercent,
                    _plan,
                    isFinalized: isFinalized);
            }
            catch (DomainValidationException) when (!required)
            {
                return HistoryOutcome.Failed;
            }
        }

        try
        {
            await _history.AppendAsync(entry, CancellationToken.None);
            _recordedEntryId = entry.Id;
            return HistoryOutcome.Recorded;
        }
        catch (UserDataStoreException) when (!required)
        {
            return HistoryOutcome.Failed;
        }
    }

    /// <summary>Stores a checkpoint of the current position. Throttled to one per 5 s unless forced; store failures are ignored (a missed checkpoint only costs recovery precision).</summary>
    private async Task SaveCheckpointAsync(bool force)
    {
        await _checkpointGate.WaitAsync();
        try
        {
            WorkoutCheckpoint? checkpoint;
            lock (_gate)
            {
                if (_checkpointsClosed || (!force && _time.GetElapsedTime(_lastCheckpointTimestamp) < CheckpointInterval))
                {
                    return;
                }

                checkpoint = BuildCheckpoint();
                if (checkpoint is not null)
                {
                    _lastCheckpointTimestamp = _time.GetTimestamp();
                }
            }

            if (checkpoint is not null)
            {
                await _checkpoints.SaveAsync(checkpoint, CancellationToken.None);
            }
        }
        catch (UserDataStoreException)
        {
            // Non-fatal by contract.
        }
        finally
        {
            _checkpointGate.Release();
        }
    }

    private WorkoutCheckpoint? BuildCheckpoint()
    {
        if (_blockIndex < 0 || PureExecutionStateMachine.IsTerminal(_state))
        {
            return null;
        }

        var paused = _state == WorkoutExecutionState.Paused;
        var running = paused ? _pausedFrom ?? WorkoutExecutionState.Active : _state;
        if (running == WorkoutExecutionState.Preparing)
        {
            return null;
        }

        var elapsed = _clock.Elapsed;
        var resting = running == WorkoutExecutionState.Resting;
        var drillIndex = resting ? 0 : _repeatingBefore ?? (_drillIndex >= 0 ? _drillIndex : _pastDrills ? _drillCount : 0);
        var inDrill = resting || _repeatingBefore is not null || _drillIndex < 0 || _countdownOrigin is null ? TimeSpan.Zero : elapsed - _countdownOrigin.Value;
        return new WorkoutCheckpoint(_plan.Id, _time.GetUtcNow(), _blockIndex, running, paused, elapsed - _segmentStart, drillIndex, inDrill < TimeSpan.Zero ? TimeSpan.Zero : inDrill, elapsed, _pacePercent, _adjustments, _historyEntryId);
    }

    /// <summary>One spoken confirmation of a pace change: waiting until the voice starts it or its cue ends without being said.</summary>
    private sealed class PaceConfirmation
    {
        public volatile bool Started;

        public Task? Speech;

        public bool IsWaiting => !Started && Speech is not { IsCompleted: true };
    }

    /// <summary>A mark that is waiting to be spoken; <see cref="Spoken"/> completes when it has been.</summary>
    private sealed class PendingMark(TimeSpan at, IReadOnlyList<CoachLine> lines)
    {
        public TimeSpan At { get; } = at;

        public IReadOnlyList<CoachLine> Lines { get; } = lines;

        public TaskCompletionSource Spoken { get; } = NewSignal();
    }

    /// <summary>Why the wait after a drill's command ended.</summary>
    private enum CommandWait
    {
        NextIsDue,
        NoneLeft,
        Replaced,
    }

    private static TaskCompletionSource NewSignal() => new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>Completes at the next state change; see <see cref="WaitStepAsync"/>.</summary>
    private Task NextWake()
    {
        lock (_gate)
        {
            return _wake.Task;
        }
    }

    private void SignalWake()
    {
        var old = _wake;
        _wake = NewSignal();
        old.TrySetResult();
    }

    private WorkoutExecutionSnapshot BuildSnapshot() =>
        new(_state, _pausedFrom, _blockIndex, _blockKind, _drillIndex, _clock.Elapsed, _clock.Elapsed - _segmentStart, _segmentEnd - _segmentStart, _pacePercent, _stopRequested, _spokenMove, _calledMoves, _cueStyle, _stance);

    private void Transition(ExecutionTrigger trigger, bool startClock = false, bool stopClock = false)
    {
        WorkoutExecutionSnapshot snapshot;
        lock (_gate)
        {
            if (!PureExecutionStateMachine.TryApply(_state, trigger, _pausedFrom, out var next))
            {
                if (trigger == ExecutionTrigger.Interrupt)
                {
                    return;
                }

                throw new InvalidOperationException($"Illegal execution transition {_state} + {trigger}.");
            }

            _state = next;
            _pausedFrom = null;
            if (startClock)
            {
                _clock.Start();
            }

            if (stopClock)
            {
                _clock.Stop();
            }

            snapshot = BuildSnapshot();
        }

        _publish(snapshot);
    }

    private static bool IsOptional(WorkoutBlock block) => block.Kind is WorkoutBlockKind.WarmUp or WorkoutBlockKind.CoolDown;

    /// <summary>When the slot of a warm-up or cool-down exercise ends: after its own time and that of every drill before it, never past the block.</summary>
    private static TimeSpan SlotEnd(RoundPlan round, int drillIndex, TimeSpan blockStart, TimeSpan blockEnd)
    {
        var end = blockStart + TimeSpan.FromTicks(round.Drills.Take(drillIndex + 1).Sum(drill => drill.Duration.Ticks));
        return end < blockEnd ? end : blockEnd;
    }

    private void SetSegment(int blockIndex, WorkoutBlockKind kind, int drillCount, TimeSpan start, TimeSpan end, bool rest = false)
    {
        WorkoutExecutionSnapshot snapshot;
        lock (_gate)
        {
            _blockIndex = blockIndex;
            _blockKind = kind;
            _drillIndex = -1;
            _spokenMove = -1;
            _calledMoves = 0;
            _drillCount = drillCount;
            _pastDrills = false;
            _drillRunning = false;
            _skipRequested = false;
            _repeatingBefore = null;
            _countdownOrigin = null;
            _segmentStart = start;
            _segmentEnd = end;
            _segmentIsRest = rest;
            snapshot = BuildSnapshot();
        }

        _publish(snapshot);
    }

    /// <summary>Marks the drill now running (its countdown has not started), or, with -1, that every drill of the block is used up.</summary>
    private void SetDrill(int drillIndex)
    {
        WorkoutExecutionSnapshot snapshot;
        lock (_gate)
        {
            _drillIndex = drillIndex;
            _spokenMove = -1;
            _calledMoves = 0;
            _pastDrills = drillIndex < 0;
            _drillRunning = drillIndex >= 0;
            _countdownOrigin = null;
            snapshot = BuildSnapshot();
        }

        _publish(snapshot);
    }

    private (TimeSpan Elapsed, int Pace) Now()
    {
        lock (_gate)
        {
            return (_clock.Elapsed, _pacePercent);
        }
    }

    private TimeSpan Elapsed => Now().Elapsed;

    private UpcomingBlock Upcoming(IReadOnlyList<WorkoutBlock> blocks, int index) =>
        index >= blocks.Count || !PureActiveWorkoutDisplay.TryGetRound(_plan, index, out var number, out var total)
            ? UpcomingBlock.Other
            : number == total && total > 1 ? UpcomingBlock.LastRound : UpcomingBlock.Round;

    private async Task RunBlockAsync(WorkoutBlock block, bool isLast, UpcomingBlock upcoming, WorkoutCheckpoint? resumePoint)
    {
        var resumeElapsed = resumePoint?.ElapsedInSegment ?? TimeSpan.Zero;
        if (resumePoint?.State != WorkoutExecutionState.Resting)
        {
            await RunWorkSegmentAsync(block, resumePoint);
            if (isLast)
            {
                return;
            }

            _ = Enqueue(Toned([PureAudioVocabulary.ForTransition(AudioTransitionCue.RoundEnd)]), AudioCuePriority.High, null);
            resumeElapsed = TimeSpan.Zero;
        }

        if (block.RestAfter > TimeSpan.Zero)
        {
            await RunRestSegmentAsync(block, upcoming, resumeElapsed);
        }
    }

    /// <summary>Runs the drills of a block for exactly its length, with the coach's time calls and encouragement when it calls combinations.</summary>
    private async Task RunWorkSegmentAsync(WorkoutBlock block, WorkoutCheckpoint? resumePoint)
    {
        var round = block.Round;
        var resumeElapsed = resumePoint?.ElapsedInSegment ?? TimeSpan.Zero;
        var start = Elapsed - resumeElapsed;
        var end = start + round.Duration;
        SetSegment(block.Index, block.Kind, round.Drills.Length, start, end);
        await SaveCheckpointAsync(force: true);
        if (block.Kind == WorkoutBlockKind.Round && resumePoint is null)
        {
            await OpenRoundAsync(block.Index);
        }

        var finisher = round.Drills[^1] is { IsFinisher: true, ExecutionMode: DrillExecutionMode.CalledCombination } last && HasPlayableCues(last) ? last : null;
        var called = round.Drills.Any(d => d.ExecutionMode == DrillExecutionMode.CalledCombination && HasPlayableCues(d));
        // The warm-up counts down its own movements; round time calls would talk over them.
        var marks = called && block.Kind != WorkoutBlockKind.WarmUp ? RunMarksAsync(PureCoachSchedule.RoundMarks(round.Duration, finisher?.Duration), start, end, resumeElapsed) : Task.CompletedTask;
        await RunDrillsAsync(block, finisher, start, end, resumePoint, called);
        SetDrill(-1);

        await WaitUntilAsync(end);

        await marks;
        _audio.Handle(new CancelPendingAudioCommand(StopCurrent: false));
    }

    /// <summary>
    /// Announces the first, middle, or final round (the final cue also applies to a one-round workout). Spoken inside the round time; the first drill starts
    /// when it has finished so command spacing is measured from real speech.
    /// </summary>
    private async Task OpenRoundAsync(int blockIndex)
    {
        IReadOnlyList<AudioFragmentKey> opening = PureActiveWorkoutDisplay.TryGetRound(_plan, blockIndex, out var number, out var total)
            ? [PureAudioVocabulary.ForRoundAnnouncement(number, total, _roundCueRandom)]
            : [PureAudioVocabulary.ForTransition(AudioTransitionCue.RoundStart)];
        await SpeakAndWaitAsync(Toned(opening), AudioCuePriority.High);
    }

    private async Task RunDrillsAsync(WorkoutBlock block, DrillPlan? finisher, TimeSpan start, TimeSpan end, WorkoutCheckpoint? resumePoint, bool hasPlayableCalls)
    {
        var round = block.Round;
        var optionalBlock = IsOptional(block);
        // A recovered block restarts the cues of the checkpointed drill, with only that drill's remaining countdown.
        var firstDrill = resumePoint?.DrillIndex ?? 0;
        var finisherStart = finisher is null ? end : end - finisher.Duration;
        // A round of calls, with or without a finisher, keeps room for its exercises; warm-up movements come first and reserve nothing against each other.
        var guardsExercises = block.Kind != WorkoutBlockKind.WarmUp && hasPlayableCalls;
        // Measured once for the round: speech estimates move with the measured voice delay, and an exercise is checked against the length its room was reserved with.
        var exerciseLengths = guardsExercises ? await ExerciseLengthsAsync(round) : null;
        var laterExercises = exerciseLengths is null ? new TimeSpan[round.Drills.Length] : ExerciseTimeAfter(round, exerciseLengths);
        var calledFlowEnded = false;
        for (var i = firstDrill; i < round.Drills.Length && !IsSkipRequested(); i++)
        {
            if (Elapsed >= end)
            {
                break;
            }

            if (!HasPlayableCues(round.Drills[i]))
            {
                continue;
            }

            // A warm-up or cool-down exercise ends with its slot however long its announcement took, and one whose slot is over (a recovered block) is not
            // announced any more.
            TimeSpan? slotEnd = optionalBlock && IsCountedDown(round.Drills[i]) ? SlotEnd(round, i, start, end) : null;
            if (slotEnd <= Elapsed)
            {
                continue;
            }

            if (round.Drills[i].ExecutionMode == DrillExecutionMode.CalledCombination)
            {
                calledFlowEnded = await RunCalledProgressionDrillAsync(block, i, finisher, finisherStart - laterExercises[i], end, calledFlowEnded);
                continue;
            }

            // Nothing before a finisher may run into its part of the block.
            if (finisher is not null && !await IntroFitsAsync(round.Drills[i], finisherStart))
            {
                continue;
            }

            // A round exercise announced with its length gets all of it, or is left out when it cannot end before the finisher (or the end) and the exercises
            // after it.
            var offset = i == firstDrill ? resumePoint?.ElapsedInDrill ?? TimeSpan.Zero : TimeSpan.Zero;
            if (IsCountedDown(round.Drills[i]) && guardsExercises)
            {
                await HoldForImminentMarkAsync();
                var length = exerciseLengths is null ? await FullLengthAsync(round.Drills[i], offset) : exerciseLengths[i] - offset;
                if (Elapsed + length > finisherStart - laterExercises[i])
                {
                    continue;
                }
            }

            SetDrill(i);
            await SaveCheckpointAsync(force: true);
            await RunDrillAsync(round.Drills[i], finisherStart, offset, slotEnd);
            EndDrill();
        }

        await RepeatCallsAfterInitialPassAsync(block, finisher, round.Drills.Length, end, calledFlowEnded);
    }

    private async Task RepeatCallsAfterInitialPassAsync(WorkoutBlock block, DrillPlan? finisher, int drillCount, TimeSpan end, bool initialFlowEnded)
    {
        if (finisher is null && !initialFlowEnded)
        {
            await RepeatCallsAsync(block, drillCount, end, end);
        }
    }

    /// <summary>Runs a called drill while preserving its position in the authored flow after the first call that no longer fits.</summary>
    private async Task<bool> RunCalledProgressionDrillAsync(WorkoutBlock block, int index, DrillPlan? finisher, TimeSpan callsEnd, TimeSpan blockEnd, bool flowEnded)
    {
        var isFinisher = finisher is not null && index == block.Round.Drills.Length - 1;
        if (flowEnded && !isFinisher)
        {
            return true;
        }

        var completed = await RunCallsInOrderAsync(block, index, finisher, callsEnd, blockEnd, allowReplay: !flowEnded);
        return flowEnded || (!completed && !isFinisher);
    }

    /// <summary>Runs a called combination in its turn; before the finisher, which is the last drill, what is left of the round is filled first.</summary>
    private async Task<bool> RunCallsInOrderAsync(WorkoutBlock block, int index, DrillPlan? finisher, TimeSpan callsEnd, TimeSpan blockEnd, bool allowReplay)
    {
        var isFinisher = finisher is not null && index == block.Round.Drills.Length - 1;
        if (isFinisher && allowReplay)
        {
            // The finisher reserves nothing after itself, so this is where it starts.
            await RepeatCallsAsync(block, index, callsEnd, blockEnd);
        }

        return await RunCalledBlockDrillAsync(index, block.Round, isFinisher, callsEnd, blockEnd);
    }

    /// <summary>
    /// Fills what is left of a round after its drills before <paramref name="before"/> are used up, as happens at a fast pace: their combinations are called
    /// again, in order, as long as one can still be finished by <paramref name="callsEnd"/>.
    /// </summary>
    private async Task RepeatCallsAsync(WorkoutBlock block, int before, TimeSpan callsEnd, TimeSpan blockEnd)
    {
        if (block.Kind != WorkoutBlockKind.Round)
        {
            return;
        }

        var calls = Enumerable.Range(0, before)
            .Where(i => block.Round.Drills[i].ExecutionMode == DrillExecutionMode.CalledCombination)
            .Where(i => PureDrillCuePlan.Create(block.Round.Drills[i], CueStyle, _stance).Units.Count > 0)
            .ToArray();
        var called = calls.Length > 0;
        while (called && !IsSkipRequested() && Elapsed < callsEnd)
        {
            called = false;
            foreach (var index in calls)
            {
                lock (_gate)
                {
                    _repeatingBefore = before;
                }

                if (!IsSkipRequested())
                {
                    if (!await RunCalledBlockDrillAsync(index, block.Round, isFinisher: false, callsEnd, blockEnd))
                    {
                        called = false;
                        break;
                    }

                    called = true;
                }
            }
        }

        lock (_gate)
        {
            _repeatingBefore = null;
        }
    }

    private async Task RunRestSegmentAsync(WorkoutBlock block, UpcomingBlock upcoming, TimeSpan resumeElapsed)
    {
        Transition(ExecutionTrigger.StartRest);
        var restStart = Elapsed - resumeElapsed;
        var restEnd = restStart + block.RestAfter;
        SetSegment(block.Index, block.Kind, 0, restStart, restEnd, rest: true);
        await SaveCheckpointAsync(force: true);
        var announcements = RunMarksAsync(PureCoachSchedule.RestMarks(block.RestAfter, upcoming), restStart, restEnd, resumeElapsed);
        await WaitUntilAsync(restEnd);
        await announcements;
        Transition(ExecutionTrigger.EndRest);
    }

    /// <summary>
    /// Runs one called combination of a block. A call of the flow that can no longer be finished before <paramref name="callsEnd"/> (the finisher or the block
    /// end, less the time of the exercises still to come) is left out; the finisher waits for that moment, its start, and repeats until the block ends.
    /// </summary>
    private async Task<bool> RunCalledBlockDrillAsync(int index, RoundPlan round, bool isFinisher, TimeSpan callsEnd, TimeSpan blockEnd)
    {
        var drill = round.Drills[index];
        var cues = PureDrillCuePlan.Create(drill, CueStyle, _stance);
        if (cues.Units.Count == 0)
        {
            return true;
        }

        var initialPace = Now().Pace;
        if (!isFinisher && (await EstimateAsync(Toned(cues.Units[0]), SpacingAt(initialPace), CommandSpeed(initialPace)) is not { } speech || !Fits(speech, drill, drill.PerformTime!.Value, callsEnd, ShouldPlayCombinationChangeEffect(drill.Techniques))))
        {
            return false;
        }

        SetDrill(index);
        await SaveCheckpointAsync(force: true);
        if (isFinisher)
        {
            // Already the current drill while waiting, so a checkpoint taken now resumes at the finisher and not at the call before it.
            await WaitUntilAsync(callsEnd);
        }

        var called = await RunCallsAsync(drill, isFinisher ? blockEnd : callsEnd, isFinisher ? FirstPerformTime(drill, round.RelativeDifficulty) : null);
        EndDrill();
        return called;
    }

    /// <summary>
    /// Speaks the complete combination and leaves the time to perform it; a changed sequence gets one transition effect before its first technique, and a finisher repeats without replaying the effect. A call cut off by a pause is spoken again after the resume, without replaying an effect once its first technique started.
    /// True when anything was called.
    /// </summary>
    private async Task<bool> RunCallsAsync(DrillPlan drill, TimeSpan deadline, TimeSpan? firstFinisherPerform)
    {
        var repeats = firstFinisherPerform is not null;
        var perform = firstFinisherPerform ?? drill.PerformTime!.Value;
        var called = false;
        while (!IsSkipRequested())
        {
            await GateAsync(_ct);
            await HoldForImminentMarkAsync();
            // Built for every call, so a switch between names and numbers applies to the next one.
            var style = CueStyle;
            var cues = PureDrillCuePlan.Create(drill, style, _stance);
            if (cues.Units.Count == 0)
            {
                return called;
            }

            var words = Toned(cues.Units[0]);
            var pace = Now().Pace;
            var estimate = await EstimateAsync(words, SpacingAt(pace), CommandSpeed(pace));
            if (estimate is not { } speech)
            {
                return called;
            }

            var playCombinationChangeEffect = ShouldPlayCombinationChangeEffect(drill.Techniques);
            if (!Fits(speech, drill, perform, deadline, playCombinationChangeEffect))
            {
                return called;
            }

            // No countdown origin is recorded: the planned slot of a call is only an estimate of the real speech, and a recovered call restarts anyway.
            await SaveCheckpointAsync(force: false);
            // While the call waited its turn other speech may have used up the time, and the user may have changed the pace or switched between names and numbers:
            // all of it is checked again as it starts, and a dropped call is re-decided.
            var allowed = perform;
            // A skip may be requested while this call is queued; do not begin its effect after that request.
            var (result, pausedMeanwhile) = await SpeakCallAsync(drill.Techniques, words, SpacingAt(pace), CommandSpeed(pace), playCombinationChangeEffect,
                () => CueStyle == style && Now().Pace == pace && !IsSkipRequested() && Fits(speech, drill, allowed, deadline, playCombinationChangeEffect));
            if (result.Outcome == AudioCueOutcome.Dropped || (result.Outcome == AudioCueOutcome.Cancelled && pausedMeanwhile))
            {
                continue;
            }

            called = true;
            await WaitPerformAsync(drill, perform, deadline);
            if (!repeats)
            {
                return called;
            }

            perform = drill.PerformTime!.Value;
        }

        return called;
    }

    /// <summary>
    /// Speaks the marks of a segment that runs from <paramref name="segmentStart"/> to <paramref name="segmentEnd"/> when the training clock reaches them; a
    /// recovered workout leaves out the marks before <paramref name="recoveredAt"/> (zero for a fresh segment). A mark is spoken ahead of any waiting call as
    /// soon as the voice is free, and dropped when it would be late or would outlast the segment.
    /// </summary>
    private Task RunMarksAsync(IReadOnlyList<CoachMark> marks, TimeSpan segmentStart, TimeSpan segmentEnd, TimeSpan recoveredAt)
    {
        var due = marks.Where(m => m.Offset >= recoveredAt).Select(m => new PendingMark(segmentStart + m.Offset, m.Lines)).ToList();
        lock (_gate)
        {
            _segmentMarks = due;
        }

        SetPendingMark(due.Count > 0 ? due[0] : null);
        return SpeakMarksAsync(due, segmentEnd);
    }

    private async Task SpeakMarksAsync(List<PendingMark> marks, TimeSpan segmentEnd)
    {
        try
        {
            for (var i = 0; i < marks.Count; i++)
            {
                var mark = marks[i];
                await WaitUntilAsync(mark.At);
                if (IsSkipRequested())
                {
                    return;
                }
                var fragments = new List<AudioFragmentKey>(mark.Lines.Count);
                foreach (var line in mark.Lines)
                {
                    if (await ResolveAsync(line) is { } fragment)
                    {
                        fragments.Add(fragment);
                    }
                }

                if (fragments.Count > 0)
                {
                    await SpeakBoundedAsync(Toned(fragments), AudioCuePriority.High, segmentEnd, mark.At + MarkLateness);
                }

                // The next mark is in place before this one is released, so a call waiting on it sees the right one.
                SetPendingMark(i + 1 < marks.Count ? marks[i + 1] : null);
                mark.Spoken.TrySetResult();
            }
        }
        finally
        {
            // Whatever ends the track early (a failing voice pack, a stop) must not leave a call waiting for a mark that will never be spoken;
            // the failure itself reaches the run when the block awaits this task.
            SetPendingMark(null);
            foreach (var mark in marks)
            {
                mark.Spoken.TrySetResult();
            }
        }
    }

    /// <summary>Speaks a coach cue only if it can end by <paramref name="latestEnd"/> and starts no later than <paramref name="latestStart"/>.</summary>
    private async Task SpeakBoundedAsync(IReadOnlyList<AudioFragmentKey> fragments, AudioCuePriority priority, TimeSpan latestEnd, TimeSpan? latestStart = null, bool unlessSkipped = false)
    {
        // The wording is chosen first, so the length checked is the length of what is spoken.
        fragments = await _audio.Handle(new ChooseTakesQuery(fragments), _ct);
        if (await EstimateAsync(fragments, TimeSpan.Zero) is not { } length)
        {
            return;
        }

        await SpeakAndWaitAsync(fragments, priority, () =>
        {
            var elapsed = Elapsed;
            return elapsed + length <= latestEnd && (latestStart is not { } latest || elapsed <= latest) && !(unlessSkipped && IsSkipRequested());
        });
    }

    private void SetPendingMark(PendingMark? mark)
    {
        lock (_gate)
        {
            _pendingMark = mark;
        }
    }

    private PendingMark? NextMark()
    {
        lock (_gate)
        {
            return _pendingMark;
        }
    }

    /// <summary>A call does not start just ahead of a mark: it waits until the mark has been spoken.</summary>
    private async Task HoldForImminentMarkAsync()
    {
        if (NextMark() is { } mark && mark.At - Elapsed <= ImminentMark)
        {
            await mark.Spoken.Task.WaitAsync(_ct);
        }
    }

    /// <summary>The key of a coach line when a voice can speak it; otherwise null.</summary>
    private async Task<AudioFragmentKey?> ResolveAsync(CoachLine line)
    {
        var key = PureCoachLines.Key(line);
        return await EstimateAsync([key], TimeSpan.Zero) is null ? null : key;
    }

    /// <summary>The first call of a finisher has not been performed yet, so it gets the full time of a new combination when that is longer than the planned repeat time.</summary>
    private TimeSpan FirstPerformTime(DrillPlan drill, int roundIntensity)
    {
        var definitions = new List<TechniqueDefinition>(drill.Techniques.Length);
        foreach (var call in drill.Techniques)
        {
            if (!TechniqueCatalog.Default.TryGet(call.TechniqueId, out var definition))
            {
                return drill.PerformTime!.Value;
            }

            definitions.Add(definition);
        }

        var full = CallTiming.Perform(definitions, _plan.SkillLevel, roundIntensity, memorised: false);
        return full > drill.PerformTime!.Value ? full : drill.PerformTime.Value;
    }

    /// <summary>
    /// The fragments in the tone of the part of the training that is running (a paused workout counts as the part it was paused in). Applied before estimating as well
    /// as speaking, because recordings of one line differ in length between tones.
    /// </summary>
    private IReadOnlyList<AudioFragmentKey> Toned(IReadOnlyList<AudioFragmentKey> fragments)
    {
        CoachMoment moment;
        lock (_gate)
        {
            var state = _state == WorkoutExecutionState.Paused ? _pausedFrom : _state;
            moment = state != WorkoutExecutionState.Active ? CoachMoment.Easy
                : _blockKind switch
                {
                    WorkoutBlockKind.Round => CoachMoment.Round,
                    WorkoutBlockKind.CoolDown => CoachMoment.CoolDown,
                    _ => CoachMoment.Easy,
                };
        }

        return PureCoachTone.Apply(fragments, moment);
    }

    private Task<TimeSpan?> EstimateAsync(IReadOnlyList<AudioFragmentKey> words, TimeSpan gap, double? speed = null) =>
        _audio.Handle(new EstimateCueQuery(words, gap, speed ?? PureSpeechSpeed.OtherCues(VoiceSpeedPercent)), _ct);

    /// <summary>Whether the optional transition effect, speech and time to perform end before <paramref name="deadline"/>.</summary>
    private bool Fits(TimeSpan speech, DrillPlan drill, TimeSpan perform, TimeSpan deadline, bool playCombinationChangeEffect = false)
    {
        var (elapsed, pace) = Now();
        var effect = playCombinationChangeEffect ? EnqueueAudioCueCommand.CombinationChangeEffectDuration : TimeSpan.Zero;
        return elapsed + effect + speech + CallWait(drill, perform, pace) <= deadline;
    }

    /// <summary>Whether a drill can still start before <paramref name="deadline"/>: there is time left and its opening announcement, if any, ends in it.</summary>
    private async Task<bool> IntroFitsAsync(DrillPlan drill, TimeSpan deadline)
    {
        var intro = await IntroAsync(drill);
        var speech = intro.Count == 0 ? TimeSpan.Zero : await EstimateAsync(intro, TimeSpan.Zero) ?? TimeSpan.Zero;
        return Elapsed + speech < deadline;
    }

    /// <summary>Waits for the time to perform, counted from now (the end of the speech), re-timed by pace changes and never past <paramref name="deadline"/>.</summary>
    private async Task WaitPerformAsync(DrillPlan drill, TimeSpan perform, TimeSpan deadline)
    {
        var spoken = Elapsed;
        while (true)
        {
            var wake = NextWake();
            if (IsSkipRequested())
            {
                return;
            }

            var (elapsed, pace) = Now();
            var due = spoken + CallWait(drill, perform, pace);
            due = due > deadline ? deadline : due;
            if (elapsed >= due)
            {
                return;
            }

            var step = elapsed + CheckpointInterval;
            await WaitStepAsync(wake, step < due ? step : due, null);
            await SaveCheckpointAsync(force: false);
        }
    }

    private async Task RunDrillAsync(DrillPlan drill, TimeSpan blockEnd, TimeSpan offsetInDrill, TimeSpan? slotEnd)
    {
        var cues = PureDrillCuePlan.Create(drill, CueStyle, _stance);
        var countdownStart = Elapsed;
        var exercise = IsCountedDown(drill);
        var intro = await IntroAsync(drill);
        if (intro.Count > 0)
        {
            // In a slot of fixed length an announcement that cannot end in it is left out, as for a recovered exercise with only moments left.
            await (slotEnd is { } latest ? SpeakBoundedAsync(intro, AudioCuePriority.Normal, latest) : SpeakAndWaitAsync(intro, AudioCuePriority.Normal));
            countdownStart = Elapsed;
        }

        if (IsSkipRequested())
        {
            return;
        }

        lock (_gate)
        {
            _countdownOrigin = slotEnd is { } slot ? slot - drill.Duration : countdownStart - offsetInDrill;
        }

        var drillEnd = slotEnd ?? countdownStart + (drill.Duration - offsetInDrill);
        if (drillEnd > blockEnd)
        {
            drillEnd = blockEnd;
        }

        var unitIndex = 0;
        var exhausted = false;
        while (!exhausted && cues.Units.Count > 0 && Elapsed < drillEnd && !IsSkipRequested())
        {
            var style = CueStyle;
            var unit = Toned(PureDrillCuePlan.Create(drill, style, _stance).UnitAt(unitIndex++)!);
            await SaveCheckpointAsync(force: false);
            var (lastStart, pace) = Now();
            var maxDelay = PureCommandSchedule.ScaledInterval(cues.UnitInterval, pace);
            // A command still waiting for the voice when the user switches between names and numbers is dropped and queued again in the new style.
            var rejected = false;
            var cue = Enqueue(unit, AudioCuePriority.Normal, maxDelay > TimeSpan.Zero ? maxDelay : null, SpacingAt(pace), startCondition: () =>
            {
                var current = CueStyle == style;
                if (!current)
                {
                    Volatile.Write(ref rejected, true);
                }

                return current;
            }, speed: CommandSpeed(pace));
            switch (await WaitForNextCommandAsync(cue, () => Volatile.Read(ref rejected), lastStart, cues.UnitInterval, drillEnd))
            {
                case CommandWait.Replaced:
                    unitIndex--;
                    break;
                case CommandWait.NoneLeft:
                    exhausted = true;
                    break;
            }
        }

        // An exercise that carries a part of the explanation has no time calls; the talk would be crowded by them.
        if (exercise)
        {
            if (IsWarmUp() && await ExplainAsync(countdownStart, drillEnd))
            {
                await SayAlmostThereAsync(drillEnd);
            }
            else
            {
                await CountDownAsync(drillEnd, drill.Duration);
            }
        }

        await WaitUntilAsync(drillEnd);
    }

    /// <summary>
    /// Waits, after a command of a drill was queued, until the next one is due and this one has ended. Returns early when no further command fits the drill, a
    /// skip ends it, or this command has to be queued again because the user switched between names and numbers before it started.
    /// </summary>
    private async Task<CommandWait> WaitForNextCommandAsync(Task<AudioCueResult> cue, Func<bool> rejectedForStyle, TimeSpan lastStart, TimeSpan interval, TimeSpan drillEnd)
    {
        TimeSpan? cueEnd = null;
        while (true)
        {
            _ct.ThrowIfCancellationRequested();
            Task wake;
            TimeSpan now;
            TimeSpan due;
            bool skipped;
            lock (_gate)
            {
                wake = _wake.Task;
                skipped = _skipRequested;
                now = _clock.Elapsed;
                if (cueEnd is null && cue.IsCompleted)
                {
                    cueEnd = now;
                }

                due = PureCommandSchedule.NextDue(lastStart, cueEnd ?? lastStart, interval, _pacePercent);
                due += SpacingAt(_pacePercent);
            }

            // Asked of the command itself: the style may have been switched back since, and a command dropped as late was not rejected for its style.
            if (!skipped && cue.IsCompletedSuccessfully && rejectedForStyle())
            {
                return CommandWait.Replaced;
            }

            if (skipped || !PureCommandSchedule.StartsBefore(due, drillEnd))
            {
                return CommandWait.NoneLeft;
            }

            if (now >= due && cueEnd is not null)
            {
                return CommandWait.NextIsDue;
            }

            // A cue that has ended would end every wait at once and keep this loop running without a pause until the next command is due.
            await WaitStepAsync(wake, now >= due ? null : due, cueEnd is null ? cue : null);
            await SaveCheckpointAsync(force: false);
        }
    }

    /// <summary>The opening announcement of a drill as it will be spoken: a thirty second exercise ends with the line that starts a thirty second block.</summary>
    private async Task<IReadOnlyList<AudioFragmentKey>> IntroAsync(DrillPlan drill)
    {
        var intro = PureDrillCuePlan.Create(drill, CueStyle, _stance).Intro;
        if (drill.Duration == ExerciseWithCountdown && IsCountedDown(drill) && intro.Count > 0 && intro[^1].Category == AudioFragmentCategory.Duration
            && await ResolveAsync(CoachLine.ThirtySecondsStart) is { } start)
        {
            intro = [.. intro.SkipLast(1), start];
        }

        return Toned(intro);
    }

    /// <summary>Whether the drill is a movement the coach announces and counts down: thirty seconds in a warm-up or cool-down, twenty in a round.</summary>
    private bool IsCountedDown(DrillPlan drill) => drill.ExecutionMode == DrillExecutionMode.Conditioning
        && (drill.Duration == ExerciseWithCountdown || drill.Duration == ShortExerciseWithCountdown)
        && HasPlayableCues(drill);

    /// <summary>Whether a saved drill still has any known technique audio to announce or repeat.</summary>
    private bool HasPlayableCues(DrillPlan drill)
    {
        var cues = PureDrillCuePlan.Create(drill, CueStyle, _stance);
        return cues.Intro.Count > 0 || cues.Units.Count > 0;
    }

    /// <summary>For each counted down drill of a round, the time its announcement and countdown need; zero for the others.</summary>
    private async Task<TimeSpan[]> ExerciseLengthsAsync(RoundPlan round)
    {
        var lengths = new TimeSpan[round.Drills.Length];
        for (var i = 0; i < round.Drills.Length; i++)
        {
            lengths[i] = IsCountedDown(round.Drills[i]) ? await FullLengthAsync(round.Drills[i], TimeSpan.Zero) : TimeSpan.Zero;
        }

        return lengths;
    }

    /// <summary>For each drill of a round, the time the exercises after it need, with a little slack for each.</summary>
    private TimeSpan[] ExerciseTimeAfter(RoundPlan round, TimeSpan[] lengths)
    {
        var after = new TimeSpan[round.Drills.Length];
        for (var i = round.Drills.Length - 2; i >= 0; i--)
        {
            after[i] = after[i + 1] + (IsCountedDown(round.Drills[i + 1]) ? lengths[i + 1] + ExerciseSlack : TimeSpan.Zero);
        }

        return after;
    }

    /// <summary>The announcement and the whole remaining countdown of a drill.</summary>
    private async Task<TimeSpan> FullLengthAsync(DrillPlan drill, TimeSpan offsetInDrill)
    {
        var intro = await IntroAsync(drill);
        var speech = intro.Count == 0 ? TimeSpan.Zero : await EstimateAsync(intro, TimeSpan.Zero) ?? TimeSpan.Zero;
        return speech + (drill.Duration - offsetInDrill);
    }

    /// <summary>Optional calm hint during warm-up or cool-down, suppressed during external playback.</summary>
    private AudioFragmentKey? HalfwayCalmHint()
    {
        WorkoutBlockKind? kind;
        lock (_gate)
        {
            kind = _blockKind;
        }

        if (kind is not (WorkoutBlockKind.WarmUp or WorkoutBlockKind.CoolDown)
            // A missing session does not provide evidence that external audio is off, so suppress the optional hint.
            || _session?.IsExternalAudioPlaying != false)
        {
            return null;
        }

        return PureCoachSchedule.CalmHint(_calmHintRandom, kind == WorkoutBlockKind.CoolDown);
    }

    /// <summary>
    /// Whether the segment's time calls include <paramref name="line"/> between <paramref name="from"/> and <paramref name="until"/>. A movement that would
    /// count down with it from <paramref name="from"/> stays quiet: hearing the same time left twice, the second before the first ran out, is confusing.
    /// </summary>
    private bool SegmentSays(CoachLine line, TimeSpan from, TimeSpan until)
    {
        lock (_gate)
        {
            return _segmentMarks.Any(m => m.At >= from && m.At < until && m.Lines.Contains(line));
        }
    }

    /// <summary>
    /// The time calls of a movement: twenty seconds left, a word of encouragement, ten seconds left, each only when the movement is long enough for it to come
    /// well after the announcement (a twenty second one gets the last call). A call the round is about to make itself is left to the round.
    /// </summary>
    private async Task CountDownAsync(TimeSpan drillEnd, TimeSpan duration)
    {
        (int Left, CoachLine? Line)[] calls = [(20, CoachLine.TwentySecondsLeft), (15, null), (10, CoachLine.TenSecondsLeft)];
        foreach (var (left, line) in calls)
        {
            var at = drillEnd - TimeSpan.FromSeconds(left);
            if (at < Elapsed || TimeSpan.FromSeconds(left + 5) >= duration || (line is { } timeCall && SegmentSays(timeCall, at, drillEnd)))
            {
                continue;
            }

            await WaitUntilAsync(at);
            if (IsSkipRequested())
            {
                return;
            }

            var phrase = line is { } coachLine ? await ResolveAsync(coachLine) : HalfwayCalmHint();
            if (phrase is not null)
            {
                await SpeakBoundedAsync(Toned([phrase]), AudioCuePriority.High, drillEnd, at + MarkLateness);
            }
        }
    }

    private bool IsWarmUp()
    {
        lock (_gate)
        {
            return _blockKind == WorkoutBlockKind.WarmUp;
        }
    }

    /// <summary>
    /// Tells up to two parts of the explanation in the quiet of an exercise, each only when it can be said whole before the exercise is nearly over. If disabled
    /// during an exercise, remaining parts are skipped for that exercise and resume at the next warm-up exercise when enabled again. True when at least one was told.
    /// </summary>
    private async Task<bool> ExplainAsync(TimeSpan announced, TimeSpan drillEnd)
    {
        var told = 0;
        var at = announced + BeforeFirstPart;
        while (_explanation.IsEnabled && told < PartsPerExercise && _explanation.Next is { } part)
        {
            // The wording is chosen first, so the length checked is the length of what is spoken.
            var words = await _audio.Handle(new ChooseTakesQuery(Toned([part])), _ct);
            if (await EstimateAsync(words, TimeSpan.Zero) is not { } length)
            {
                _explanation.GiveUp();
                break;
            }

            // No waiting for a part that cannot be said any more: the exercise's own calls and the next announcement stay on time.
            var latestStart = drillEnd - ExplanationTail - length;
            if (at > latestStart)
            {
                break;
            }

            await WaitUntilAsync(at);
            if (!_explanation.IsEnabled)
            {
                break;
            }

            using var playback = CancellationTokenSource.CreateLinkedTokenSource(_ct);
            lock (_gate)
            {
                if (!_explanation.IsEnabled)
                {
                    break;
                }

                _warmUpExplanationPlayback = playback;
            }

            bool spoke;
            try
            {
                spoke = await SpeakWholeAsync(words, latestStart, playback.Token);
            }
            finally
            {
                lock (_gate)
                {
                    if (ReferenceEquals(_warmUpExplanationPlayback, playback))
                    {
                        _warmUpExplanationPlayback = null;
                    }
                }
            }

            if (!spoke)
            {
                break;
            }

            _explanation.Told();
            told++;
            at = Elapsed + BetweenParts;
        }

        return told > 0;
    }

    /// <summary>Speaks a cue that has to start by <paramref name="latestStart"/>, again after a pause cut it off; true when it was said to its end.</summary>
    private async Task<bool> SpeakWholeAsync(IReadOnlyList<AudioFragmentKey> words, TimeSpan latestStart, CancellationToken cancellationToken)
    {
        while (_explanation.IsEnabled && Elapsed <= latestStart && !IsSkipRequested())
        {
            (AudioCueResult Result, bool PausedMeanwhile) spoken;
            try
            {
                spoken = await SpeakOnceAsync(words, AudioCuePriority.Normal, default,
                    () => _explanation.IsEnabled && Elapsed <= latestStart && !IsSkipRequested(), cancellationToken: cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested && !_ct.IsCancellationRequested)
            {
                return false;
            }

            var (result, pausedMeanwhile) = spoken;
            if (result.Outcome == AudioCueOutcome.Played)
            {
                return true;
            }

            if (cancellationToken.IsCancellationRequested || !_explanation.IsEnabled)
            {
                return false;
            }

            if (!(result.Outcome == AudioCueOutcome.Cancelled && pausedMeanwhile))
            {
                break;
            }
        }

        return false;
    }

    private async Task SayAlmostThereAsync(TimeSpan drillEnd)
    {
        var at = drillEnd - AlmostThereLeft;
        await WaitUntilAsync(at);
        if (!IsSkipRequested())
        {
            await SpeakBoundedAsync(Toned([PureWarmUpExplanation.AlmostThere]), AudioCuePriority.High, drillEnd, at + MarkLateness, unlessSkipped: true);
        }
    }

    /// <summary>Marks the drill as over, so a skip arriving between two drills is refused instead of being accepted and then erased by the next drill.</summary>
    private void EndDrill()
    {
        lock (_gate)
        {
            _drillRunning = false;
        }
    }

    private bool IsSkipRequested()
    {
        lock (_gate)
        {
            return _skipRequested;
        }
    }

    /// <summary>Queues a cue unless the workout is paused, in which case it is reported as cancelled without reaching the audio scheduler.</summary>
    private Task<AudioCueResult> Enqueue(IReadOnlyList<AudioFragmentKey> fragments, AudioCuePriority priority, TimeSpan? maxStartDelay, TimeSpan fragmentGap = default, Func<bool>? startCondition = null, Action<int>? fragmentStarted = null, double? speed = null, CancellationToken? cancellationToken = null, bool prependCombinationEffect = false)
    {
        lock (_gate)
        {
            if (_state == WorkoutExecutionState.Paused)
            {
                return Task.FromResult(AudioCueResult.Of(AudioCueOutcome.Cancelled));
            }

            var command = new EnqueueAudioCueCommand(fragments, priority, maxStartDelay, fragmentGap, startCondition, fragmentStarted,
                speed ?? PureSpeechSpeed.OtherCues(VoiceSpeedPercent), prependCombinationEffect);
            return _audio.Handle(command, cancellationToken ?? _ct);
        }
    }

    /// <summary>
    /// Speaks a cue and waits for it; if a pause cut it off (or refused it), speaks it again after the resume. A cue that
    /// cannot be spoken at all (voice pack lacks a fragment, player failure) does not stop the workout: the caller carries on
    /// without that announcement, because nothing is playing that its timers would have to wait for.
    /// </summary>
    private async Task SpeakAndWaitAsync(IReadOnlyList<AudioFragmentKey> fragments, AudioCuePriority priority, Func<bool>? startCondition = null)
    {
        while (true)
        {
            var (result, pausedMeanwhile) = await SpeakOnceAsync(fragments, priority, default, startCondition);
            if (!(result.Outcome == AudioCueOutcome.Cancelled && pausedMeanwhile))
            {
                return;
            }
        }
    }

    /// <summary>Speaks a called combination once and records its sequence when the first spoken technique starts.</summary>
    private async Task<(AudioCueResult Result, bool PausedMeanwhile)> SpeakCallAsync(IReadOnlyList<TechniqueCall> combination, IReadOnlyList<AudioFragmentKey> moves, TimeSpan moveGap, double speed, bool playCombinationChangeEffect, Func<bool> startCondition)
    {
        int drill;
        lock (_gate)
        {
            drill = _drillIndex;
        }

        try
        {
            return await SpeakOnceAsync(moves, AudioCuePriority.Normal, moveGap, startCondition, move =>
            {
                if (move == 0)
                {
                    RememberAnnouncedCombination(combination);
                }

                return ShowSpokenMove(drill, move, moves.Count);
            }, speed, prependCombinationEffect: playCombinationChangeEffect);
        }
        finally
        {
            if (ShowSpokenMove(drill, -1, moves.Count) is { } snapshot)
            {
                _publish(snapshot);
            }
        }
    }

    /// <summary>Whether this typed technique sequence differs from the last called combination whose first spoken technique started.</summary>
    private bool ShouldPlayCombinationChangeEffect(IReadOnlyList<TechniqueCall> combination)
    {
        lock (_gate)
        {
            return _lastAnnouncedCombination is { } previous && !previous.SequenceEqual(combination);
        }
    }

    /// <summary>Remembers a combination as announced at the start of its first spoken technique.</summary>
    private void RememberAnnouncedCombination(IReadOnlyList<TechniqueCall> combination)
    {
        lock (_gate)
        {
            _lastAnnouncedCombination = combination;
        }
    }

    private WorkoutExecutionSnapshot? ShowSpokenMove(int drill, int move, int callLength)
    {
        lock (_gate)
        {
            // A move reported just as a skip cuts the voice off is not shown.
            var cutOff = move >= 0 && _skipRequested;
            if (_drillIndex != drill || _state == WorkoutExecutionState.Paused || _spokenMove == move || cutOff)
            {
                return null;
            }

            _spokenMove = move;
            if (move >= 0)
            {
                _calledMoves = callLength;
            }

            return BuildSnapshot();
        }
    }

    /// <summary>Speaks a cue once, waiting first for a pending resume, and reports whether a pause happened while it was queued or spoken.</summary>
    private async Task<(AudioCueResult Result, bool PausedMeanwhile)> SpeakOnceAsync(IReadOnlyList<AudioFragmentKey> fragments, AudioCuePriority priority, TimeSpan fragmentGap, Func<bool>? startCondition = null, Func<int, WorkoutExecutionSnapshot?>? fragmentStarted = null, double? speed = null, CancellationToken? cancellationToken = null, bool prependCombinationEffect = false)
    {
        _ct.ThrowIfCancellationRequested();
        var cueCancellation = cancellationToken ?? _ct;
        cueCancellation.ThrowIfCancellationRequested();
        await GateAsync(cueCancellation);
        var pausesBefore = 0;
        Task<AudioCueResult> cue = null!;
        var enqueueInProgress = fragmentStarted is not null;
        var deferredSnapshots = fragmentStarted is null ? null : new List<WorkoutExecutionSnapshot>();
        Action<int>? callback = fragmentStarted is null
            ? null
            : position =>
            {
                var snapshot = fragmentStarted(position);
                if (snapshot is null)
                {
                    return;
                }

                var publishNow = false;
                lock (_gate)
                {
                    if (enqueueInProgress)
                    {
                        deferredSnapshots!.Add(snapshot);
                    }
                    else
                    {
                        publishNow = true;
                    }
                }

                if (publishNow)
                {
                    _publish(snapshot);
                }
            };
        WorkoutExecutionSnapshot[]? snapshotsToPublish = null;
        lock (_gate)
        {
            try
            {
                pausesBefore = _pauseCount;
                cue = Enqueue(fragments, priority, null, fragmentGap, startCondition, callback, speed, cueCancellation, prependCombinationEffect);
            }
            finally
            {
                if (deferredSnapshots is not null)
                {
                    enqueueInProgress = false;
                    if (deferredSnapshots.Count > 0)
                    {
                        snapshotsToPublish = [.. deferredSnapshots];
                        deferredSnapshots.Clear();
                    }
                }
            }
        }

        if (snapshotsToPublish is not null)
        {
            foreach (var snapshot in snapshotsToPublish)
            {
                _publish(snapshot);
            }
        }

        var result = await cue;
        _ct.ThrowIfCancellationRequested();
        lock (_gate)
        {
            return (result, _pauseCount != pausesBefore || _state == WorkoutExecutionState.Paused);
        }
    }

    private Task GateAsync(CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            return _state == WorkoutExecutionState.Paused ? _resumed.Task.WaitAsync(cancellationToken) : Task.CompletedTask;
        }
    }

    /// <summary>Waits until the training clock reaches <paramref name="target"/>, keeping the checkpoint fresh on long silent stretches (rests, self-paced drills).</summary>
    private async Task WaitUntilAsync(TimeSpan target)
    {
        _ct.ThrowIfCancellationRequested();
        while (true)
        {
            var wake = NextWake();
            if (Elapsed >= target || IsSkipRequested())
            {
                return;
            }

            var step = Elapsed + CheckpointInterval;
            await WaitStepAsync(wake, step < target ? step : target, null);
            await SaveCheckpointAsync(force: false);
        }
    }

    /// <summary>
    /// One wait step: blocks while paused, then sleeps until the training clock reaches <paramref name="target"/>, the optional
    /// <paramref name="alsoWaitFor"/> task finishes, or any state change wakes it. Callers loop and re-evaluate. They take <paramref name="wake"/>
    /// before they read the state they decide on, so a change made between that and this wait still ends it.
    /// </summary>
    private async Task WaitStepAsync(Task wake, TimeSpan? target, Task? alsoWaitFor)
    {
        _ct.ThrowIfCancellationRequested();
        await GateAsync(_ct);
        TimeSpan remaining = Timeout.InfiniteTimeSpan;
        lock (_gate)
        {
            if (target is { } t)
            {
                remaining = t - _clock.Elapsed;
            }
        }

        if (target is not null && remaining <= TimeSpan.Zero)
        {
            return;
        }

        using var cts = CancellationTokenSource.CreateLinkedTokenSource(_ct);
        var waits = new List<Task> { wake };
        Task? delay = null;
        if (target is not null)
        {
            delay = Task.Delay(remaining, _time, cts.Token);
            waits.Add(delay);
        }

        if (alsoWaitFor is not null)
        {
            waits.Add(alsoWaitFor);
        }

        await Task.WhenAny(waits);
        await cts.CancelAsync();
        if (delay is not null)
        {
            try
            {
                await delay;
            }
            catch (OperationCanceledException)
            {
                // The sleep was cut short on purpose; the caller re-checks the clock.
            }
        }

        _ct.ThrowIfCancellationRequested();
    }

}
