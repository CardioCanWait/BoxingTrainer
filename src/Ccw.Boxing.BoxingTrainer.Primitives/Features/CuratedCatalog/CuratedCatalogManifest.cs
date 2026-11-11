using System.Collections.Immutable;

namespace Ccw.Boxing.BoxingTrainer.Primitives.Features.CuratedCatalog;

/// <summary>
/// The parsed remote catalog (<c>catalog.json</c>): the list of curated workouts currently published. Ids are unique,
/// order is preserved as published. Immutable.
/// </summary>
public sealed record CuratedCatalogManifest
{
    /// <summary>Creates a validated catalog.</summary>
    /// <exception cref="CuratedCatalogException">An id appears more than once.</exception>
    public CuratedCatalogManifest(IEnumerable<CuratedCatalogEntry> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);
        Entries = [.. entries];
        var duplicate = Entries.GroupBy(e => e.Id, StringComparer.Ordinal).FirstOrDefault(g => g.Count() > 1);
        if (duplicate is not null)
        {
            throw new CuratedCatalogException(CuratedCatalogError.InvalidContent, $"Workout id '{duplicate.Key}' is listed more than once.");
        }
    }

    /// <summary>Published workouts.</summary>
    public ImmutableArray<CuratedCatalogEntry> Entries { get; }
}
