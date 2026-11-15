using System.Collections.Immutable;
using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;

namespace Ccw.Sports.BoxingTrainer.Domain.Generation;

/// <summary>
/// Immutable per-technique <see cref="TechniqueEmphasis"/> overrides; every technique not listed is
/// <see cref="TechniqueEmphasis.Normal"/>. Used by the generators to scale selection weights
/// (<see cref="WeightPercent"/>), to exclude techniques and to find the techniques a round must contain
/// (<see cref="MandatoryIds"/>). Compared structurally; enumeration order is the ordinal order of ids so generation stays deterministic.
/// </summary>
public sealed class EmphasisProfile : IEquatable<EmphasisProfile>
{
    private readonly ImmutableSortedDictionary<string, TechniqueEmphasis> _levels;

    /// <summary>Profile with no overrides.</summary>
    public static EmphasisProfile Default { get; } = new(ImmutableSortedDictionary.Create<string, TechniqueEmphasis>(StringComparer.Ordinal));

    private EmphasisProfile(ImmutableSortedDictionary<string, TechniqueEmphasis> levels)
    {
        _levels = levels;
    }

    /// <summary>Creates a profile from explicit levels; entries equal to <see cref="TechniqueEmphasis.Normal"/> are dropped.</summary>
    public static EmphasisProfile Create(IEnumerable<KeyValuePair<string, TechniqueEmphasis>> levels)
    {
        ArgumentNullException.ThrowIfNull(levels);
        var builder = ImmutableSortedDictionary.CreateBuilder<string, TechniqueEmphasis>(StringComparer.Ordinal);
        foreach (var (id, level) in levels)
        {
            Guard.NotBlank(id, nameof(levels));
            Guard.Defined(level, nameof(levels));
            if (level == TechniqueEmphasis.Normal)
            {
                builder.Remove(id);
            }
            else
            {
                builder[id] = level;
            }
        }

        return new EmphasisProfile(builder.ToImmutable());
    }

    /// <summary>The level of a technique.</summary>
    public TechniqueEmphasis Get(string techniqueId) =>
        _levels.TryGetValue(techniqueId, out var level) ? level : TechniqueEmphasis.Normal;

    /// <summary>Returns a copy with one technique's level changed.</summary>
    public EmphasisProfile With(string techniqueId, TechniqueEmphasis level) =>
        Create(_levels.SetItem(Guard.NotBlank(techniqueId, nameof(techniqueId)), Guard.Defined(level, nameof(level))));

    /// <summary>Ids of the techniques at <see cref="TechniqueEmphasis.Mandatory"/>, in ordinal order.</summary>
    public ImmutableArray<string> MandatoryIds =>
        [.. _levels.Where(p => p.Value == TechniqueEmphasis.Mandatory).Select(p => p.Key)];

    /// <summary>Whether the technique may be generated at all.</summary>
    public bool IsAllowed(string techniqueId) => Get(techniqueId) != TechniqueEmphasis.Excluded;

    /// <summary>Selection weight of a technique: its baseline weight scaled by its level (0, 50, 100, 300 and 300 percent).</summary>
    public int WeightPercent(TechniqueDefinition technique)
    {
        ArgumentNullException.ThrowIfNull(technique);
        var percent = Get(technique.Id) switch
        {
            TechniqueEmphasis.Excluded => 0,
            TechniqueEmphasis.Reduced => 50,
            TechniqueEmphasis.Normal => 100,
            _ => 300,
        };
        return technique.BaselineWeight * percent;
    }

    /// <inheritdoc />
    public bool Equals(EmphasisProfile? other) =>
        other is not null && _levels.Count == other._levels.Count && _levels.All(p => other._levels.TryGetValue(p.Key, out var v) && v == p.Value);

    /// <inheritdoc />
    public override bool Equals(object? obj) => Equals(obj as EmphasisProfile);

    /// <inheritdoc />
    public override int GetHashCode()
    {
        var hash = new HashCode();
        foreach (var (id, level) in _levels)
        {
            hash.Add(id, StringComparer.Ordinal);
            hash.Add(level);
        }

        return hash.ToHashCode();
    }
}
