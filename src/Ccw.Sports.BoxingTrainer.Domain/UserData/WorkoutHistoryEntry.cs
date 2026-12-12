using System.Collections.Immutable;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;

namespace Ccw.Sports.BoxingTrainer.Domain.UserData;

/// <summary>
/// One finished (or abandoned) training session as shown in the history and consumed by the feedback and recommendation logic: when it ended,
/// the sport and objective, how long the user actually trained, every pace change and whether the plan was completed. New entries retain the exact
/// immutable plan that was started so history can reproduce and favorite it; older entries may have no plan. The timestamp is normalised to UTC with whole milliseconds so the stored form
/// round-trips exactly. Persisted through <c>IWorkoutHistoryPort</c>; entries are identified by <see cref="Id"/>.
/// </summary>
public sealed record WorkoutHistoryEntry : IEquatable<WorkoutHistoryEntry>
{
    /// <summary>Creates an entry; throws <see cref="DomainValidationException"/> when an invariant is violated.</summary>
    public WorkoutHistoryEntry(
        string id,
        DateTimeOffset completedAt,
        CombatSport sport,
        WorkoutObjective objective,
        TimeSpan duration,
        WorkoutCompletionStatus status,
        IEnumerable<PaceAdjustment>? paceAdjustments = null,
        string? workoutPlanId = null,
        int? finalPacePercent = null,
        WorkoutPlan? plan = null,
        string? unreadablePlanJson = null,
        bool isFinalized = true)
    {
        Id = Guard.NotBlank(id, nameof(id));
        CompletedAt = Guard.UtcMilliseconds(completedAt);
        Sport = Guard.Defined(sport, nameof(sport));
        Objective = Guard.Defined(objective, nameof(objective));
        Duration = Guard.Positive(duration, nameof(duration));
        Status = Guard.Defined(status, nameof(status));
        PaceAdjustments = ValidateTimeline(ImmutableLists.Snapshot(paceAdjustments ?? [], nameof(paceAdjustments), requireNonEmpty: false), Duration);
        WorkoutPlanId = workoutPlanId is null ? null : Guard.NotBlank(workoutPlanId, nameof(workoutPlanId)).Trim();
        FinalPacePercent = finalPacePercent is { } pace ? Guard.InRange(pace, PaceAdjustment.MinPacePercent, int.MaxValue, nameof(finalPacePercent)) : null;
        if (plan is not null && (plan.Sport != Sport || plan.Objective != Objective))
        {
            throw new DomainValidationException("plan must match the history sport and objective.");
        }

        Plan = plan;
        UnreadablePlanJson = unreadablePlanJson;
        IsFinalized = isFinalized;
    }

    private static ImmutableArray<PaceAdjustment> ValidateTimeline(ImmutableArray<PaceAdjustment> adjustments, TimeSpan duration)
    {
        var previous = TimeSpan.Zero;
        foreach (var adjustment in adjustments)
        {
            if (adjustment.Offset > duration)
            {
                throw new DomainValidationException($"paceAdjustments offset {adjustment.Offset} lies beyond the session duration {duration}.");
            }

            if (adjustment.Offset < previous)
            {
                throw new DomainValidationException("paceAdjustments must be in chronological order.");
            }

            previous = adjustment.Offset;
        }

        return adjustments;
    }

    /// <summary>Unique id of the entry.</summary>
    public string Id { get; }

    /// <summary>When the session ended, in UTC.</summary>
    public DateTimeOffset CompletedAt { get; }

    /// <summary>Sport the session was trained for.</summary>
    public CombatSport Sport { get; }

    /// <summary>Objective of the workout.</summary>
    public WorkoutObjective Objective { get; }

    /// <summary>How long the user actually trained.</summary>
    public TimeSpan Duration { get; }

    /// <summary>Whether the plan was finished.</summary>
    public WorkoutCompletionStatus Status { get; }

    /// <summary>Pace changes in chronological order; every offset lies within <see cref="Duration"/> (both are measured on the same elapsed-training-time clock).</summary>
    public ImmutableArray<PaceAdjustment> PaceAdjustments { get; }

    /// <summary>Id of the <see cref="WorkoutPlan"/> that was trained, when known.</summary>
    public string? WorkoutPlanId { get; }

    /// <summary>Pace the session was running at when it ended, in hundredths of the normal pace; null for sessions recorded before this was kept.</summary>
    public int? FinalPacePercent { get; }

    /// <summary>The exact immutable workout plan started for this session; null for legacy entries recorded before plan snapshots were stored.</summary>
    public WorkoutPlan? Plan { get; }

    /// <summary>Opaque JSON for a snapshot this app version cannot interpret; retained so later history writes do not erase newer plan data.</summary>
    public string? UnreadablePlanJson { get; }

    /// <summary>Whether the session has ended and its duration and outcome are final; false while the exact started plan is held for an active or recoverable run.</summary>
    public bool IsFinalized { get; }

    /// <inheritdoc />
    public bool Equals(WorkoutHistoryEntry? other) =>
        other is not null
        && Id == other.Id
        && CompletedAt == other.CompletedAt
        && Sport == other.Sport
        && Objective == other.Objective
        && Duration == other.Duration
        && Status == other.Status
        && WorkoutPlanId == other.WorkoutPlanId
        && FinalPacePercent == other.FinalPacePercent
        && IsFinalized == other.IsFinalized
        && UnreadablePlanJson == other.UnreadablePlanJson
        && Equals(Plan, other.Plan)
        && ImmutableLists.SequenceEqual(PaceAdjustments, other.PaceAdjustments);

    /// <inheritdoc />
    public override int GetHashCode() =>
        HashCode.Combine(Id, CompletedAt, Sport, Objective, Duration, Status, WorkoutPlanId, HashCode.Combine(FinalPacePercent, ImmutableLists.Hash(PaceAdjustments), Plan, UnreadablePlanJson, IsFinalized));
}
