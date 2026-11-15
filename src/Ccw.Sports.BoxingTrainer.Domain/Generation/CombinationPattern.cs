using System.Collections.Immutable;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;

namespace Ccw.Sports.BoxingTrainer.Domain.Generation;

/// <summary>One stretch of a <see cref="CombinationPattern"/>: a slot kind repeated between <see cref="Min"/> and <see cref="Max"/> times.</summary>
public sealed record PatternPhase
{
    /// <summary>Creates a validated phase.</summary>
    public PatternPhase(CombinationSlot slot, int min, int max)
    {
        Slot = Guard.Defined(slot, nameof(slot));
        Min = Guard.InRange(min, 1, 8, nameof(min));
        Max = Guard.InRange(max, min, 8, nameof(max));
    }

    /// <summary>Slot kind of every position in the phase.</summary>
    public CombinationSlot Slot { get; }

    /// <summary>Fewest repetitions.</summary>
    public int Min { get; }

    /// <summary>Most repetitions.</summary>
    public int Max { get; }
}

/// <summary>
/// A combination template: an ordered list of <see cref="PatternPhase"/>s (for example "punches, then a defence, then
/// counter-punches"), the lowest skill level it suits and the objectives it is favoured for. The generator instantiates
/// a pattern into concrete slot kinds, then fills each slot from the transition matrix, so the number of distinct
/// combinations comes from the grammar and not from authored sequences. Immutable.
/// </summary>
public sealed class CombinationPattern
{
    /// <summary>Creates a validated pattern.</summary>
    public CombinationPattern(string name, SkillLevel minimumSkill, IEnumerable<WorkoutObjective> preferredObjectives, IEnumerable<PatternPhase> phases)
    {
        Name = Guard.NotBlank(name, nameof(name));
        MinimumSkill = Guard.Defined(minimumSkill, nameof(minimumSkill));
        PreferredObjectives = [.. (preferredObjectives ?? throw new DomainValidationException("preferredObjectives must not be null.")).Distinct()];
        Phases = ImmutableLists.Snapshot(phases, nameof(phases), requireNonEmpty: true);
    }

    /// <summary>Stable pattern name (diagnostics and tests).</summary>
    public string Name { get; }

    /// <summary>Lowest skill level the pattern is used at.</summary>
    public SkillLevel MinimumSkill { get; }

    /// <summary>Objectives for which the pattern is chosen more often.</summary>
    public ImmutableArray<WorkoutObjective> PreferredObjectives { get; }

    /// <summary>Ordered phases.</summary>
    public ImmutableArray<PatternPhase> Phases { get; }

    /// <summary>Fewest positions the pattern can have.</summary>
    public int MinLength => Phases.Sum(p => p.Min);

    /// <summary>Most positions the pattern can have.</summary>
    public int MaxLength => Phases.Sum(p => p.Max);
}
