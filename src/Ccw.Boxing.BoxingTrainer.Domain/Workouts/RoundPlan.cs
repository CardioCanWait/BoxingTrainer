using System.Collections.Immutable;

namespace Ccw.Boxing.BoxingTrainer.Domain.Workouts;

/// <summary>
/// One round (or block) of a workout: a fixed-length window with its own focus, an ordered list of
/// <see cref="DrillPlan"/>s, a relative difficulty and an optional work/rest <see cref="IntervalSchedule"/>.
/// The round duration is authoritative and is not changed by runtime pace adjustments. Immutable and validated.
/// </summary>
public sealed record RoundPlan : IEquatable<RoundPlan>
{
    /// <summary>Smallest allowed relative difficulty.</summary>
    public const int MinDifficulty = 1;

    /// <summary>Largest allowed relative difficulty.</summary>
    public const int MaxDifficulty = 10;

    /// <summary>Creates a validated round.</summary>
    /// <param name="id">Identifier unique within the workout.</param>
    /// <param name="focus">Focus of this round (may differ from the workout objective).</param>
    /// <param name="duration">Length of the round.</param>
    /// <param name="drills">Non-empty drills; their summed duration must fit in <paramref name="duration"/>.</param>
    /// <param name="relativeDifficulty">1 (easiest) to 10 (hardest), relative to the workout.</param>
    /// <param name="restAfter">Rest following this round (zero when none).</param>
    /// <param name="intervals">Optional work/rest structure; its total must fit in <paramref name="duration"/>.</param>
    public RoundPlan(
        string id,
        WorkoutObjective focus,
        TimeSpan duration,
        IEnumerable<DrillPlan> drills,
        int relativeDifficulty,
        TimeSpan restAfter,
        IntervalSchedule? intervals = null)
    {
        Id = Guard.NotBlank(id, nameof(id));
        Focus = Guard.Defined(focus, nameof(focus));
        Duration = Guard.Positive(duration, nameof(duration));
        Drills = ImmutableLists.Snapshot(drills, nameof(drills), requireNonEmpty: true);
        RelativeDifficulty = Guard.InRange(relativeDifficulty, MinDifficulty, MaxDifficulty, nameof(relativeDifficulty));
        RestAfter = Guard.NotNegative(restAfter, nameof(restAfter));
        Intervals = intervals;

        var drillTotal = Drills.Aggregate(TimeSpan.Zero, (sum, drill) => sum + drill.Duration);
        if (drillTotal > Duration)
        {
            throw new DomainValidationException($"The drills ({drillTotal}) exceed the round duration ({Duration}).");
        }

        if (Intervals is not null && Intervals.TotalDuration > Duration)
        {
            throw new DomainValidationException("The interval schedule exceeds the round duration.");
        }

        var duplicate = Drills.GroupBy(d => d.Id, StringComparer.Ordinal).FirstOrDefault(g => g.Count() > 1);
        if (duplicate is not null)
        {
            throw new DomainValidationException($"Drill id '{duplicate.Key}' is used more than once in round '{Id}'.");
        }
    }

    /// <summary>Identifier unique within the workout.</summary>
    public string Id { get; }

    /// <summary>Focus of the round.</summary>
    public WorkoutObjective Focus { get; }

    /// <summary>Length of the round.</summary>
    public TimeSpan Duration { get; }

    /// <summary>Ordered drills (never empty).</summary>
    public ImmutableArray<DrillPlan> Drills { get; }

    /// <summary>Difficulty from 1 to 10 relative to the workout.</summary>
    public int RelativeDifficulty { get; }

    /// <summary>Rest following the round; zero when none.</summary>
    public TimeSpan RestAfter { get; }

    /// <summary>Optional work/rest structure inside the round.</summary>
    public IntervalSchedule? Intervals { get; }

    /// <inheritdoc />
    public bool Equals(RoundPlan? other) =>
        other is not null
        && Id == other.Id && Focus == other.Focus && Duration == other.Duration
        && RelativeDifficulty == other.RelativeDifficulty && RestAfter == other.RestAfter
        && Equals(Intervals, other.Intervals)
        && ImmutableLists.SequenceEqual(Drills, other.Drills);

    /// <inheritdoc />
    public override int GetHashCode() =>
        HashCode.Combine(Id, Focus, Duration, RelativeDifficulty, RestAfter, Intervals, ImmutableLists.Hash(Drills));
}
