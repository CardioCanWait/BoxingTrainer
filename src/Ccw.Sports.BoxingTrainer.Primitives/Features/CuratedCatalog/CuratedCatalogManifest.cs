using System.Collections.Immutable;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.CuratedCatalog;

/// <summary>
/// The parsed remote catalog (<c>catalog.json</c>): the list of curated workouts currently published. Ids are unique,
/// order is preserved as published. Immutable.
/// </summary>
public sealed record CuratedCatalogManifest
{
    /// <summary>Creates a validated catalog.</summary>
    /// <param name="catalogVersion">Publication revision of the whole catalog, starting at 1 and increasing with every publication.</param>
    /// <param name="entries">Published workouts.</param>
    /// <exception cref="CuratedCatalogException">The version is below 1 or an id appears more than once.</exception>
    public CuratedCatalogManifest(int catalogVersion, IEnumerable<CuratedCatalogEntry> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);
        CatalogVersion = catalogVersion >= 1
            ? catalogVersion
            : throw new CuratedCatalogException(CuratedCatalogError.InvalidContent, "'catalogVersion' must be at least 1.");
        Entries = [.. entries];
        var duplicate = Entries.GroupBy(e => e.Id, StringComparer.Ordinal).FirstOrDefault(g => g.Count() > 1);
        if (duplicate is not null)
        {
            throw new CuratedCatalogException(CuratedCatalogError.InvalidContent, $"Workout id '{duplicate.Key}' is listed more than once.");
        }
    }

    /// <summary>Publication revision of the catalog.</summary>
    public int CatalogVersion { get; }

    /// <summary>Published workouts.</summary>
    public ImmutableArray<CuratedCatalogEntry> Entries { get; }
}
