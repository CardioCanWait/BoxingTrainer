using System.Collections.Immutable;

namespace Ccw.Sports.BoxingTrainer.Domain.Workouts;

/// <summary>
/// One drill inside a <see cref="RoundPlan"/>: an ordered technique sequence plus how the coach delivers it
/// (<see cref="DrillExecutionMode"/>), its duration and timing intentions. Timing is expressed as intentions
/// (command spacing, repeat cadence) rather than audio timestamps so the runtime can apply Slower/Faster pace changes
/// to future scheduling. The drill never counts repetitions. Immutable and validated; compared structurally.
/// </summary>
public sealed record DrillPlan : IEquatable<DrillPlan>
{
    /// <summary>Creates a validated drill.</summary>
    /// <param name="id">Identifier unique within the workout.</param>
    /// <param name="focus">Training focus of the drill.</param>
    /// <param name="executionMode">How the coach delivers the drill.</param>
    /// <param name="techniques">Ordered, non-empty technique sequence (snapshot is taken).</param>
    /// <param name="duration">Time allotted to the whole drill.</param>
    /// <param name="commandInterval">Intended spacing between announced techniques (not larger than the duration).</param>
    /// <param name="repeatInterval">Cadence at which the coach repeats the combination; required for coach-paced repetition and forbidden otherwise.</param>
    /// <param name="isFinisher">Whether this is a short high-effort finisher.</param>
    public DrillPlan(
        string id,
        WorkoutObjective focus,
        DrillExecutionMode executionMode,
        IEnumerable<TechniqueCall> techniques,
        TimeSpan duration,
        TimeSpan commandInterval,
        TimeSpan? repeatInterval = null,
        bool isFinisher = false)
    {
        Id = Guard.NotBlank(id, nameof(id));
        Focus = Guard.Defined(focus, nameof(focus));
        ExecutionMode = Guard.Defined(executionMode, nameof(executionMode));
        Techniques = ImmutableLists.Snapshot(techniques, nameof(techniques), requireNonEmpty: true);
        Duration = Guard.Positive(duration, nameof(duration));
        CommandInterval = Guard.NotNegative(commandInterval, nameof(commandInterval));
        if (CommandInterval > Duration)
        {
            throw new DomainValidationException("commandInterval must not exceed the drill duration.");
        }

        if (executionMode == DrillExecutionMode.CoachPacedRepetition)
        {
            if (repeatInterval is null)
            {
                throw new DomainValidationException("repeatInterval is required for coach-paced repetition.");
            }

            Guard.Positive(repeatInterval.Value, nameof(repeatInterval));
        }
        else if (repeatInterval is not null)
        {
            throw new DomainValidationException("repeatInterval is only valid for coach-paced repetition.");
        }

        RepeatInterval = repeatInterval;
        IsFinisher = isFinisher;
    }

    /// <summary>Identifier unique within the workout.</summary>
    public string Id { get; }

    /// <summary>Training focus of the drill.</summary>
    public WorkoutObjective Focus { get; }

    /// <summary>Coaching style.</summary>
    public DrillExecutionMode ExecutionMode { get; }

    /// <summary>Ordered technique sequence (never empty).</summary>
    public ImmutableArray<TechniqueCall> Techniques { get; }

    /// <summary>Time allotted to the drill.</summary>
    public TimeSpan Duration { get; }

    /// <summary>Intended spacing between announced techniques.</summary>
    public TimeSpan CommandInterval { get; }

    /// <summary>Coach repeat cadence; set only for <see cref="DrillExecutionMode.CoachPacedRepetition"/>.</summary>
    public TimeSpan? RepeatInterval { get; }

    /// <summary>True for a short high-effort finisher.</summary>
    public bool IsFinisher { get; }

    /// <inheritdoc />
    public bool Equals(DrillPlan? other) =>
        other is not null
        && Id == other.Id && Focus == other.Focus && ExecutionMode == other.ExecutionMode
        && Duration == other.Duration && CommandInterval == other.CommandInterval
        && RepeatInterval == other.RepeatInterval && IsFinisher == other.IsFinisher
        && ImmutableLists.SequenceEqual(Techniques, other.Techniques);

    /// <inheritdoc />
    public override int GetHashCode() =>
        HashCode.Combine(Id, Focus, ExecutionMode, Duration, CommandInterval, RepeatInterval, IsFinisher, ImmutableLists.Hash(Techniques));
}
