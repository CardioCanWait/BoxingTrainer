using System.Collections.Immutable;
using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;

namespace Ccw.Sports.BoxingTrainer.Domain.Execution;

/// <summary>
/// Snapshot of a running workout that is enough to offer to continue it after the app was killed: which plan, which
/// block (warm-up, rounds and cooldown numbered in order), the running state (preparing, in the block, or in its rest) and whether it was paused, how far
/// into that segment, the total training time so far, the pace in force and every pace change made. The checkpoint
/// holds no copy of the plan and no audio position (after a kill the interrupted cue is gone): recovery restarts the cues of the recorded drill; <see cref="WorkoutPlanId"/> links to it. Immutable and validated; timestamps are
/// normalised to UTC with whole milliseconds. Written by the execution engine through <c>IWorkoutCheckpointPort</c>.
/// </summary>
public sealed record WorkoutCheckpoint : IEquatable<WorkoutCheckpoint>
{
    /// <summary>Creates a checkpoint; throws <see cref="DomainValidationException"/> when an invariant is violated.</summary>
    public WorkoutCheckpoint(
        string workoutPlanId,
        DateTimeOffset savedAt,
        int blockIndex,
        WorkoutExecutionState state,
        bool isPaused,
        TimeSpan elapsedInSegment,
        int drillIndex,
        TimeSpan elapsedInDrill,
        TimeSpan trainingElapsed,
        int pacePercent,
        IEnumerable<PaceAdjustment>? paceAdjustments = null,
        string? historyEntryId = null)
    {
        WorkoutPlanId = Guard.NotBlank(workoutPlanId, nameof(workoutPlanId));
        SavedAt = Guard.UtcMilliseconds(savedAt);
        BlockIndex = Guard.InRange(blockIndex, 0, 10_000, nameof(blockIndex));
        State = state is WorkoutExecutionState.Preparing or WorkoutExecutionState.Active or WorkoutExecutionState.Resting
            ? state
            : throw new DomainValidationException("A checkpoint records a running state (Preparing, Active or Resting); pausing is recorded by isPaused.");
        IsPaused = isPaused;
        ElapsedInSegment = Guard.NotNegative(elapsedInSegment, nameof(elapsedInSegment));
        DrillIndex = Guard.InRange(drillIndex, 0, 10_000, nameof(drillIndex));
        ElapsedInDrill = Guard.NotNegative(elapsedInDrill, nameof(elapsedInDrill));
        TrainingElapsed = Guard.NotNegative(trainingElapsed, nameof(trainingElapsed));
        PacePercent = Guard.InRange(pacePercent, PaceAdjustment.MinPacePercent, int.MaxValue, nameof(pacePercent));
        PaceAdjustments = ImmutableLists.Snapshot(paceAdjustments ?? [], nameof(paceAdjustments), requireNonEmpty: false);
        HistoryEntryId = historyEntryId is null ? null : Guard.NotBlank(historyEntryId, nameof(historyEntryId)).Trim();
    }

    /// <summary>Id of the <see cref="WorkoutPlan"/> being trained.</summary>
    public string WorkoutPlanId { get; }

    /// <summary>When the snapshot was taken, UTC.</summary>
    public DateTimeOffset SavedAt { get; }

    /// <summary>Zero-based position among warm-up, rounds and cooldown.</summary>
    public int BlockIndex { get; }

    /// <summary>The running state at the time: Preparing, Active (inside the block) or Resting (in the rest after the block). When <see cref="IsPaused"/> is set, it is the state that was paused.</summary>
    public WorkoutExecutionState State { get; }

    /// <summary>True when the user had paused; recovery then comes back paused in <see cref="State"/>.</summary>
    public bool IsPaused { get; }

    /// <summary>Time spent so far inside the current block or rest.</summary>
    public TimeSpan ElapsedInSegment { get; }

    /// <summary>
    /// Zero-based drill the block was in; equal to the block's drill count once all drills are used up (only the rest of the round's
    /// time is left). Zero when <see cref="State"/> is Resting.
    /// </summary>
    public int DrillIndex { get; }

    /// <summary>Countdown time already used inside that drill (after its opening announcement); zero while the announcement is still to be spoken.</summary>
    public TimeSpan ElapsedInDrill { get; }

    /// <summary>Total training time so far (pauses excluded).</summary>
    public TimeSpan TrainingElapsed { get; }

    /// <summary>Pace in force as percent of nominal.</summary>
    public int PacePercent { get; }

    /// <summary>Pace changes made so far, chronological.</summary>
    public ImmutableArray<PaceAdjustment> PaceAdjustments { get; }

    /// <summary>History entry created for this started session, used to update the same record after recovery; null for checkpoints from older app versions.</summary>
    public string? HistoryEntryId { get; }

    /// <inheritdoc />
    public bool Equals(WorkoutCheckpoint? other) =>
        other is not null
        && WorkoutPlanId == other.WorkoutPlanId && SavedAt == other.SavedAt && BlockIndex == other.BlockIndex
        && State == other.State && IsPaused == other.IsPaused && ElapsedInSegment == other.ElapsedInSegment && DrillIndex == other.DrillIndex && ElapsedInDrill == other.ElapsedInDrill && TrainingElapsed == other.TrainingElapsed
        && PacePercent == other.PacePercent && ImmutableLists.SequenceEqual(PaceAdjustments, other.PaceAdjustments) && HistoryEntryId == other.HistoryEntryId;

    /// <inheritdoc />
    public override int GetHashCode() =>
        HashCode.Combine(WorkoutPlanId, SavedAt, BlockIndex, State, IsPaused, ElapsedInSegment, HashCode.Combine(DrillIndex, ElapsedInDrill, TrainingElapsed, PacePercent, ImmutableLists.Hash(PaceAdjustments), HistoryEntryId));
}
