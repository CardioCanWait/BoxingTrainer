namespace Ccw.Sports.BoxingTrainer.Primitives.Features.CuratedCatalog;

/// <summary>How a catalog sync ended.</summary>
public enum CuratedCatalogSyncOutcome
{
    /// <summary>The catalog was fetched and the cache now matches it (possibly with nothing to change).</summary>
    Synced = 1,

    /// <summary>The catalog could not be downloaded; the cache is untouched and remains usable.</summary>
    Offline = 2,

    /// <summary>The downloaded catalog was unreadable or unsupported; the cache is untouched.</summary>
    CatalogRejected = 3,

    /// <summary>The downloaded catalog is older than the cached one (stale CDN edge); the cache is untouched.</summary>
    StaleCatalogIgnored = 4,

    /// <summary>The new cache index could not be stored, so the previous cache stays in force unchanged.</summary>
    CacheWriteFailed = 5,
}

/// <summary>
/// Result of the application's <c>SyncCuratedCatalogCommand</c>. A sync never throws for network or content problems; it reports them here so callers
/// can log or ignore them. <see cref="Problems"/> holds one diagnostic line per workout that was skipped (download failed, validation
/// refused, cache write failed); such workouts keep their previously cached version, if any, and are retried by the next sync.
/// </summary>
public sealed record CuratedCatalogSyncResult(
    CuratedCatalogSyncOutcome Outcome,
    int Added,
    int Updated,
    int Removed,
    IReadOnlyList<string> Problems)
{
    /// <summary>A result for an outcome that touched nothing.</summary>
    public static CuratedCatalogSyncResult Untouched(CuratedCatalogSyncOutcome outcome, string? problem = null) =>
        new(outcome, 0, 0, 0, problem is null ? [] : [problem]);
}
