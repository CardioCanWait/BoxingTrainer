using System.Collections.Immutable;
using Ccw.Boxing.BoxingTrainer.Domain.UserData;
using Ccw.Boxing.BoxingTrainer.Domain.Workouts;

namespace Ccw.Boxing.BoxingTrainer.Domain.Execution;

/// <summary>
/// Snapshot of a running workout that is enough to offer to continue it after the app was killed: which plan, which
/// block (warm-up, rounds and cooldown numbered in order), whether the user was in the block or in its rest, how far
/// into that segment, the total training time so far, the pace in force and every pace change made. The checkpoint
/// holds no copy of the plan; <see cref="WorkoutPlanId"/> links to it. Immutable and validated; timestamps are
/// normalised to UTC with whole milliseconds. Written by the execution engine through <c>IWorkoutCheckpointPort</c>.
/// </summary>
public sealed record WorkoutCheckpoint : IEquatable<WorkoutCheckpoint>
{
    /// <summary>Creates a checkpoint; throws <see cref="DomainValidationException"/> when an invariant is violated.</summary>
    public WorkoutCheckpoint(
        string workoutPlanId,
        DateTimeOffset savedAt,
        int blockIndex,
        bool inRest,
        TimeSpan elapsedInSegment,
        TimeSpan trainingElapsed,
        int pacePercent,
        IEnumerable<PaceAdjustment>? paceAdjustments = null)
    {
        WorkoutPlanId = Guard.NotBlank(workoutPlanId, nameof(workoutPlanId));
        SavedAt = Guard.UtcMilliseconds(savedAt);
        BlockIndex = Guard.InRange(blockIndex, 0, 10_000, nameof(blockIndex));
        InRest = inRest;
        ElapsedInSegment = Guard.NotNegative(elapsedInSegment, nameof(elapsedInSegment));
        TrainingElapsed = Guard.NotNegative(trainingElapsed, nameof(trainingElapsed));
        PacePercent = Guard.InRange(pacePercent, PaceAdjustment.MinPacePercent, PaceAdjustment.MaxPacePercent, nameof(pacePercent));
        PaceAdjustments = ImmutableLists.Snapshot(paceAdjustments ?? [], nameof(paceAdjustments), requireNonEmpty: false);
    }

    /// <summary>Id of the <see cref="WorkoutPlan"/> being trained.</summary>
    public string WorkoutPlanId { get; }

    /// <summary>When the snapshot was taken, UTC.</summary>
    public DateTimeOffset SavedAt { get; }

    /// <summary>Zero-based position among warm-up, rounds and cooldown.</summary>
    public int BlockIndex { get; }

    /// <summary>True when the user was in the rest that follows the block, false when inside the block.</summary>
    public bool InRest { get; }

    /// <summary>Time spent so far inside the current block or rest.</summary>
    public TimeSpan ElapsedInSegment { get; }

    /// <summary>Total training time so far (pauses excluded).</summary>
    public TimeSpan TrainingElapsed { get; }

    /// <summary>Pace in force as percent of nominal.</summary>
    public int PacePercent { get; }

    /// <summary>Pace changes made so far, chronological.</summary>
    public ImmutableArray<PaceAdjustment> PaceAdjustments { get; }

    /// <inheritdoc />
    public bool Equals(WorkoutCheckpoint? other) =>
        other is not null
        && WorkoutPlanId == other.WorkoutPlanId && SavedAt == other.SavedAt && BlockIndex == other.BlockIndex
        && InRest == other.InRest && ElapsedInSegment == other.ElapsedInSegment && TrainingElapsed == other.TrainingElapsed
        && PacePercent == other.PacePercent && ImmutableLists.SequenceEqual(PaceAdjustments, other.PaceAdjustments);

    /// <inheritdoc />
    public override int GetHashCode() =>
        HashCode.Combine(WorkoutPlanId, SavedAt, BlockIndex, InRest, ElapsedInSegment, TrainingElapsed, PacePercent, ImmutableLists.Hash(PaceAdjustments));
}
