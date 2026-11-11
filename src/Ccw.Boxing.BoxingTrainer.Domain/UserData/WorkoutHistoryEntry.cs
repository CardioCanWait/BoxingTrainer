using System.Collections.Immutable;
using Ccw.Boxing.BoxingTrainer.Domain.Workouts;

namespace Ccw.Boxing.BoxingTrainer.Domain.UserData;

/// <summary>
/// One finished (or abandoned) training session as shown in the history and consumed by the feedback and recommendation logic: when it ended,
/// the sport and objective, how long the user actually trained, every pace change and whether the plan was completed. It deliberately holds no
/// copy of the plan; <see cref="WorkoutPlanId"/> only links to it. The timestamp is normalised to UTC with whole milliseconds so the stored form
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
        string? workoutPlanId = null)
    {
        Id = Guard.NotBlank(id, nameof(id));
        CompletedAt = Guard.UtcMilliseconds(completedAt);
        Sport = Guard.Defined(sport, nameof(sport));
        Objective = Guard.Defined(objective, nameof(objective));
        Duration = Guard.Positive(duration, nameof(duration));
        Status = Guard.Defined(status, nameof(status));
        PaceAdjustments = ImmutableLists.Snapshot(paceAdjustments ?? [], nameof(paceAdjustments), requireNonEmpty: false);
        WorkoutPlanId = workoutPlanId is null ? null : Guard.NotBlank(workoutPlanId, nameof(workoutPlanId));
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

    /// <summary>Pace changes in the order they happened.</summary>
    public ImmutableArray<PaceAdjustment> PaceAdjustments { get; }

    /// <summary>Id of the <see cref="WorkoutPlan"/> that was trained, when known.</summary>
    public string? WorkoutPlanId { get; }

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
        && ImmutableLists.SequenceEqual(PaceAdjustments, other.PaceAdjustments);

    /// <inheritdoc />
    public override int GetHashCode() =>
        HashCode.Combine(Id, CompletedAt, Sport, Objective, Duration, Status, WorkoutPlanId, ImmutableLists.Hash(PaceAdjustments));
}
