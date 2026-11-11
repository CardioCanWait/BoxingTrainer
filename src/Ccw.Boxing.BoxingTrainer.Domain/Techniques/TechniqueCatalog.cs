using System.Collections.Immutable;
using Ccw.Boxing.BoxingTrainer.Domain.Workouts;

namespace Ccw.Boxing.BoxingTrainer.Domain.Techniques;

/// <summary>
/// Immutable, validated vocabulary of <see cref="TechniqueDefinition"/>s keyed by technique id. It is the single source
/// of technique metadata for sport rulesets (<see cref="SportRuleset"/>), the transition grammar and, via BXT-4, the
/// combination generator. <see cref="Default"/> holds the V1 vocabulary for boxing, kickboxing and Muay Thai (no
/// clinch work); custom catalogues can be built for tests or future sports. Deterministic: enumeration order is the
/// construction order.
/// </summary>
public sealed class TechniqueCatalog
{
    private static readonly Lazy<TechniqueCatalog> DefaultCatalog = new(() => new TechniqueCatalog(DefaultTechniqueVocabulary.Create()));

    private readonly ImmutableDictionary<string, TechniqueDefinition> _byId;

    /// <summary>Creates a catalogue, rejecting duplicate technique ids and duplicate audio keys.</summary>
    public TechniqueCatalog(IEnumerable<TechniqueDefinition> definitions)
    {
        var all = ImmutableLists.Snapshot(definitions, nameof(definitions), requireNonEmpty: true);
        var builder = ImmutableDictionary.CreateBuilder<string, TechniqueDefinition>(StringComparer.Ordinal);
        var audioKeys = new HashSet<string>(StringComparer.Ordinal);
        foreach (var definition in all)
        {
            if (!builder.TryAdd(definition.Id, definition))
            {
                throw new DomainValidationException($"Duplicate technique id '{definition.Id}'.");
            }

            if (!audioKeys.Add(definition.AudioKey))
            {
                throw new DomainValidationException($"Duplicate audio key '{definition.AudioKey}'.");
            }
        }

        _byId = builder.ToImmutable();
        All = all;
    }

    /// <summary>The V1 technique vocabulary.</summary>
    public static TechniqueCatalog Default => DefaultCatalog.Value;

    /// <summary>Every definition in declaration order.</summary>
    public ImmutableArray<TechniqueDefinition> All { get; }

    /// <summary>Returns the definition for <paramref name="id"/>, or throws <see cref="DomainValidationException"/> when unknown.</summary>
    public TechniqueDefinition Get(string id) =>
        TryGet(id, out var definition) ? definition : throw new DomainValidationException($"Unknown technique id '{id}'.");

    /// <summary>Looks up a definition by id.</summary>
    public bool TryGet(string? id, out TechniqueDefinition definition)
    {
        if (id is not null && _byId.TryGetValue(id, out var found))
        {
            definition = found;
            return true;
        }

        definition = null!;
        return false;
    }

    /// <summary>Whether the catalogue contains the id.</summary>
    public bool Contains(string? id) => id is not null && _byId.ContainsKey(id);

    /// <summary>All definitions of one category, in declaration order.</summary>
    public IEnumerable<TechniqueDefinition> InCategory(TechniqueCategory category) => All.Where(d => d.Category == category);
}
