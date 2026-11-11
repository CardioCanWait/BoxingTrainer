using Ccw.Boxing.BoxingTrainer.Application.Features.Audio;
using Ccw.Boxing.BoxingTrainer.Application.Features.Audio.Commands;
using Ccw.Boxing.BoxingTrainer.Application.Features.Audio.Services;
using Ccw.Boxing.BoxingTrainer.Domain.Audio;
using Ccw.Boxing.BoxingTrainer.Domain.Execution;
using Ccw.Boxing.BoxingTrainer.Domain.UserData;
using Ccw.Boxing.BoxingTrainer.Domain.Workouts;
using Ccw.Boxing.BoxingTrainer.Primitives.Features.Audio;
using Ccw.Boxing.BoxingTrainer.Primitives.Features.Execution;

namespace Ccw.Boxing.BoxingTrainer.Application.Features.Execution.Infrastructure;

/// <summary>
/// One execution of a <see cref="WorkoutPlan"/>. It walks the blocks of the plan on a <see cref="TrainingClock"/>: the
/// round length is fixed on that clock, drills run inside it, spoken commands go through <see cref="AudioInstructionService"/>
/// one cue at a time, and the exercise countdown of a drill with an opening announcement starts only when that announcement
/// has finished. Pausing stops the clock and cuts speech off; waiting code sleeps on the injected <see cref="TimeProvider"/>
/// and wakes on every state change so it can re-evaluate. Every state change goes through
/// <see cref="PureExecutionStateMachine"/>. Owned by <c>WorkoutExecutionService</c>, which creates one per started workout;
/// all mutable state is guarded by one lock.
/// </summary>
internal sealed class WorkoutRun
{
    private readonly WorkoutPlan _plan;
    private readonly AudioInstructionService _audio;
    private readonly TimeProvider _time;
    private readonly CancellationToken _ct;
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
    private TimeSpan _segmentStart;
    private TimeSpan _segmentEnd;
    private int _pacePercent = PurePaceLadder.NominalPercent;

    public WorkoutRun(WorkoutPlan plan, AudioInstructionService audio, TimeProvider time, Action<WorkoutExecutionSnapshot> publish, CancellationToken cancellationToken)
    {
        _plan = plan;
        _audio = audio;
        _time = time;
        _publish = publish;
        _ct = cancellationToken;
        _clock = new TrainingClock(time, TimeSpan.Zero);
    }

    /// <summary>Current view of the run.</summary>
    public WorkoutExecutionSnapshot Snapshot()
    {
        lock (_gate)
        {
            return BuildSnapshot();
        }
    }

    /// <summary>Pauses; false when the state does not allow it.</summary>
    public bool Pause()
    {
        WorkoutExecutionSnapshot snapshot;
        lock (_gate)
        {
            var previous = _state;
            if (!PureExecutionStateMachine.TryApply(_state, ExecutionTrigger.Pause, null, out var next))
            {
                return false;
            }

            _state = next;
            _pausedFrom = previous;
            _pauseCount++;
            _clock.Stop();
            _resumed = NewSignal();
            SignalWake();
            snapshot = BuildSnapshot();

            // Inside the lock: a cue can only be queued while not paused (see Enqueue), so no cue can slip in between the state change and the cut-off,
            // and a resume cannot run before the cut-off and have it stop audio after the workout went on.
            _audio.Handle(new CancelPendingAudioCommand(StopCurrent: true));
        }

        _publish(snapshot);
        return true;
    }

    /// <summary>Resumes; false when not paused.</summary>
    public bool Resume()
    {
        WorkoutExecutionSnapshot snapshot;
        lock (_gate)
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

            _resumed.TrySetResult();
            SignalWake();
            snapshot = BuildSnapshot();
        }

        _publish(snapshot);
        return true;
    }

    /// <summary>Runs the whole workout and returns how it ended.</summary>
    public async Task<WorkoutRunSummary> ExecuteAsync()
    {
        try
        {
            _publish(Snapshot());
            await SpeakAndWaitAsync([PureAudioVocabulary.ForTransition(AudioTransitionCue.GetReady)], AudioCuePriority.High);
            Transition(ExecutionTrigger.Begin, startClock: true);

            var blocks = PureWorkoutTimeline.Blocks(_plan);
            foreach (var block in blocks)
            {
                await RunBlockAsync(block, isLast: block.Index == blocks.Count - 1);
            }

            Transition(ExecutionTrigger.Finish, stopClock: true);
            await SpeakAndWaitAsync([PureAudioVocabulary.ForTransition(AudioTransitionCue.WorkoutComplete)], AudioCuePriority.High);
        }
        catch (OperationCanceledException) when (_ct.IsCancellationRequested)
        {
            Transition(ExecutionTrigger.Interrupt, stopClock: true);
        }
        catch
        {
            Transition(ExecutionTrigger.Interrupt, stopClock: true);
            throw;
        }
        finally
        {
            _audio.Handle(new CancelPendingAudioCommand(StopCurrent: false));
        }

        lock (_gate)
        {
            return new WorkoutRunSummary(_plan.Id, _state, _clock.Elapsed, [.. _adjustments]);
        }
    }

    private static TaskCompletionSource NewSignal() => new(TaskCreationOptions.RunContinuationsAsynchronously);

    private void SignalWake()
    {
        var old = _wake;
        _wake = NewSignal();
        old.TrySetResult();
    }

    private WorkoutExecutionSnapshot BuildSnapshot() =>
        new(_state, _pausedFrom, _blockIndex, _blockKind, _drillIndex, _clock.Elapsed, _clock.Elapsed - _segmentStart, _segmentEnd - _segmentStart, _pacePercent);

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

    private void SetSegment(int blockIndex, WorkoutBlockKind kind, int drillIndex, TimeSpan start, TimeSpan end)
    {
        WorkoutExecutionSnapshot snapshot;
        lock (_gate)
        {
            _blockIndex = blockIndex;
            _blockKind = kind;
            _drillIndex = drillIndex;
            _segmentStart = start;
            _segmentEnd = end;
            snapshot = BuildSnapshot();
        }

        _publish(snapshot);
    }

    private void SetDrill(int drillIndex)
    {
        WorkoutExecutionSnapshot snapshot;
        lock (_gate)
        {
            _drillIndex = drillIndex;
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

    private async Task RunBlockAsync(WorkoutBlock block, bool isLast)
    {
        var round = block.Round;
        var start = Elapsed;
        var end = start + round.Duration;
        SetSegment(block.Index, block.Kind, -1, start, end);
        if (block.Kind == WorkoutBlockKind.Round)
        {
            // Spoken inside the round time; the first drill starts when it has finished so command spacing is measured from real speech.
            await SpeakAndWaitAsync([PureAudioVocabulary.ForTransition(AudioTransitionCue.RoundStart)], AudioCuePriority.High);
        }

        for (var i = 0; i < round.Drills.Length && Elapsed < end; i++)
        {
            SetDrill(i);
            await RunDrillAsync(round.Drills[i], end);
        }

        SetDrill(-1);
        await WaitUntilAsync(end);
        _audio.Handle(new CancelPendingAudioCommand(StopCurrent: false));
        if (isLast)
        {
            return;
        }

        _ = Enqueue([PureAudioVocabulary.ForTransition(AudioTransitionCue.RoundEnd)], AudioCuePriority.High, null);
        if (block.RestAfter > TimeSpan.Zero)
        {
            Transition(ExecutionTrigger.StartRest);
            var restStart = Elapsed;
            SetSegment(block.Index, block.Kind, -1, restStart, restStart + block.RestAfter);
            _ = Enqueue([PureAudioVocabulary.ForTransition(AudioTransitionCue.RestStart)], AudioCuePriority.High, null);
            await WaitUntilAsync(restStart + block.RestAfter);
            Transition(ExecutionTrigger.EndRest);
        }
    }

    private async Task RunDrillAsync(DrillPlan drill, TimeSpan blockEnd)
    {
        var cues = PureDrillCuePlan.Create(drill);
        var countdownStart = Elapsed;
        if (cues.Intro.Count > 0)
        {
            await SpeakAndWaitAsync(cues.Intro, AudioCuePriority.Normal);
            countdownStart = Elapsed;
        }

        var drillEnd = countdownStart + drill.Duration;
        if (drillEnd > blockEnd)
        {
            drillEnd = blockEnd;
        }

        var unitIndex = 0;
        var exhausted = false;
        while (!exhausted && cues.Units.Count > 0 && Elapsed < drillEnd)
        {
            var unit = cues.UnitAt(unitIndex++)!;
            var (lastStart, pace) = Now();
            var maxDelay = PureCommandSchedule.ScaledInterval(cues.UnitInterval, pace);
            var cue = Enqueue(unit, AudioCuePriority.Normal, maxDelay > TimeSpan.Zero ? maxDelay : null);
            TimeSpan? cueEnd = null;
            while (true)
            {
                _ct.ThrowIfCancellationRequested();
                TimeSpan now;
                TimeSpan due;
                lock (_gate)
                {
                    now = _clock.Elapsed;
                    if (cueEnd is null && cue.IsCompleted)
                    {
                        cueEnd = now;
                    }

                    due = PureCommandSchedule.NextDue(lastStart, cueEnd ?? lastStart, cues.UnitInterval, _pacePercent);
                }

                if (!PureCommandSchedule.StartsBefore(due, drillEnd))
                {
                    exhausted = true;
                    break;
                }

                if (now >= due && cueEnd is not null)
                {
                    break;
                }

                await WaitStepAsync(now >= due ? null : due, cue);
            }
        }

        await WaitUntilAsync(drillEnd);
    }

    /// <summary>Queues a cue unless the workout is paused, in which case it is reported as cancelled without reaching the audio scheduler.</summary>
    private Task<AudioCueResult> Enqueue(IReadOnlyList<AudioFragmentKey> fragments, AudioCuePriority priority, TimeSpan? maxStartDelay)
    {
        lock (_gate)
        {
            return _state == WorkoutExecutionState.Paused
                ? Task.FromResult(AudioCueResult.Of(AudioCueOutcome.Cancelled))
                : _audio.Handle(new EnqueueAudioCueCommand(fragments, priority, maxStartDelay), _ct);
        }
    }

    /// <summary>
    /// Speaks a cue and waits for it; if a pause cut it off (or refused it), speaks it again after the resume. A cue that
    /// cannot be spoken at all (voice pack lacks a fragment, player failure) does not stop the workout: the caller carries on
    /// without that announcement, because nothing is playing that its timers would have to wait for.
    /// </summary>
    private async Task SpeakAndWaitAsync(IReadOnlyList<AudioFragmentKey> fragments, AudioCuePriority priority)
    {
        while (true)
        {
            _ct.ThrowIfCancellationRequested();
            await GateAsync();
            int pausesBefore;
            Task<AudioCueResult> cue;
            lock (_gate)
            {
                pausesBefore = _pauseCount;
                cue = Enqueue(fragments, priority, null);
            }

            var result = await cue;
            bool pausedMeanwhile;
            lock (_gate)
            {
                pausedMeanwhile = _pauseCount != pausesBefore || _state == WorkoutExecutionState.Paused;
            }

            if (!(result.Outcome == AudioCueOutcome.Cancelled && pausedMeanwhile))
            {
                return;
            }
        }
    }

    private Task GateAsync()
    {
        lock (_gate)
        {
            return _state == WorkoutExecutionState.Paused ? _resumed.Task.WaitAsync(_ct) : Task.CompletedTask;
        }
    }

    private async Task WaitUntilAsync(TimeSpan target)
    {
        while (Elapsed < target)
        {
            await WaitStepAsync(target, null);
        }
    }

    /// <summary>
    /// One wait step: blocks while paused, then sleeps until the training clock reaches <paramref name="target"/>, the optional
    /// <paramref name="alsoWaitFor"/> task finishes, or any state change wakes it. Callers loop and re-evaluate.
    /// </summary>
    private async Task WaitStepAsync(TimeSpan? target, Task? alsoWaitFor)
    {
        _ct.ThrowIfCancellationRequested();
        await GateAsync();
        Task wake;
        TimeSpan remaining = Timeout.InfiniteTimeSpan;
        lock (_gate)
        {
            wake = _wake.Task;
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
