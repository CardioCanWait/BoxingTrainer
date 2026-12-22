using System.Collections.Immutable;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;

namespace Ccw.Sports.BoxingTrainer.Domain.Techniques;

/// <summary>
/// Precomputed transition table for one catalogue, ruleset and skill level: the techniques that are legal under the
/// ruleset, introduced at or below the level and not reserved for authored workouts (<see cref="TechniqueDefinition.IsAuthoredOnly"/>), and for each of them which others may directly follow
/// (<see cref="TransitionRules"/>). This is the lookup the combination generator (BXT-4) walks. Immutable; ordering
/// follows the catalogue so enumeration is deterministic. Counter helpers answer which defences meet an incoming
/// strike and which strikes may follow a defence.
/// </summary>
public sealed class TransitionMatrix
{
    private readonly ImmutableDictionary<string, TechniqueDefinition> _techniqueById;
    private readonly ImmutableDictionary<string, ImmutableArray<TechniqueDefinition>> _successors;

    private TransitionMatrix(SportRuleset ruleset, SkillLevel level, ImmutableArray<TechniqueDefinition> techniques)
    {
        Ruleset = ruleset;
        Level = level;
        Techniques = techniques;
        _techniqueById = techniques.ToImmutableDictionary(t => t.Id, StringComparer.Ordinal);
        _successors = techniques.ToImmutableDictionary(
            from => from.Id,
            from => techniques.Where(to => TransitionRules.Evaluate(from, to).IsValid).ToImmutableArray(),
            StringComparer.Ordinal);
    }

    /// <summary>Ruleset the matrix was built for.</summary>
    public SportRuleset Ruleset { get; }

    /// <summary>Highest skill level of techniques included.</summary>
    public SkillLevel Level { get; }

    /// <summary>Techniques included in the matrix, in catalogue order.</summary>
    public ImmutableArray<TechniqueDefinition> Techniques { get; }

    /// <summary>Builds the matrix for the techniques of <paramref name="catalog"/> legal under <paramref name="ruleset"/> up to <paramref name="level"/>.</summary>
    public static TransitionMatrix Create(TechniqueCatalog catalog, SportRuleset ruleset, SkillLevel level = SkillLevel.Advanced)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(ruleset);
        Guard.Defined(level, nameof(level));
        var techniques = ruleset.LegalTechniques(catalog).Where(t => t.MinimumSkill <= level && !t.IsAuthoredOnly).ToImmutableArray();
        return new TransitionMatrix(ruleset, level, techniques);
    }

    /// <summary>Whether the id is part of the matrix (legal under the ruleset and available at the level).</summary>
    public bool Contains(string? id) => id is not null && _techniqueById.ContainsKey(id);

    /// <summary>Returns the included technique with the given id, or throws <see cref="DomainValidationException"/>.</summary>
    public TechniqueDefinition Get(string id) =>
        id is not null && _techniqueById.TryGetValue(id, out var technique)
            ? technique
            : throw new DomainValidationException($"Technique '{id}' is not available under {Ruleset} at {Level}.");

    /// <summary>Evaluates a transition between two included techniques.</summary>
    public TransitionVerdict Evaluate(string fromId, string toId) => TransitionRules.Evaluate(Get(fromId), Get(toId));

    /// <summary>Whether <paramref name="toId"/> may directly follow <paramref name="fromId"/>; false when either is not included.</summary>
    public bool IsValid(string? fromId, string? toId) =>
        fromId is not null && toId is not null && _successors.TryGetValue(fromId, out var next) && next.Any(t => t.Id == toId);

    /// <summary>The techniques that may directly follow <paramref name="fromId"/>, in catalogue order.</summary>
    public ImmutableArray<TechniqueDefinition> Successors(string fromId)
    {
        Get(fromId);
        return _successors[fromId];
    }

    /// <summary>Included defences that answer the given incoming strike.</summary>
    public IEnumerable<TechniqueDefinition> Defenses(string incomingId)
    {
        var incoming = Get(incomingId);
        if (!incoming.IsStrike)
        {
            throw new DomainValidationException($"Technique '{incomingId}' is not a strike.");
        }

        return Techniques.Where(t => t.Answers(incoming));
    }

    /// <summary>Included strikes that may be thrown as a counter right after <paramref name="defenseId"/>.</summary>
    public IEnumerable<TechniqueDefinition> CounterStrikes(string defenseId)
    {
        var defense = Get(defenseId);
        if (defense.Category != TechniqueCategory.Defense)
        {
            throw new DomainValidationException($"Technique '{defenseId}' is not a defence.");
        }

        return _successors[defenseId].Where(t => t.IsStrike);
    }
}
