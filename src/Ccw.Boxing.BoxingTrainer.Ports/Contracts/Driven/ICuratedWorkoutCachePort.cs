namespace Ccw.Boxing.BoxingTrainer.Ports.Contracts.Driven;

/// <summary>
/// External boundary to the on-device store of curated workouts, which keeps them usable offline: one index document (the catalog
/// describing what is cached) plus one file per cache key (a validated safe name made of letters, digits, '-' and '_'). The index is the commit point: callers write new workout files first, then the index, and only then delete files the new index no longer references.
/// Implementations never throw for missing, unreadable or corrupt data or for failed writes: reads return null, writes and deletes return
/// false. A write replaces the previous content atomically, so a crash never leaves a half-written file readable. Only cancellation
/// surfaces as an exception.
/// </summary>
public interface ICuratedWorkoutCachePort
{
    /// <summary>Reads the cached index document; null when none exists or it cannot be read.</summary>
    Task<byte[]?> ReadIndexAsync(CancellationToken cancellationToken = default);

    /// <summary>Replaces the cached index document; false when it could not be stored.</summary>
    Task<bool> WriteIndexAsync(byte[] content, CancellationToken cancellationToken = default);

    /// <summary>Reads one cached workout file; null when absent or unreadable.</summary>
    Task<byte[]?> ReadWorkoutAsync(string cacheKey, CancellationToken cancellationToken = default);

    /// <summary>Stores one workout file; false when it could not be stored.</summary>
    Task<bool> WriteWorkoutAsync(string cacheKey, byte[] content, CancellationToken cancellationToken = default);

    /// <summary>Removes one cached workout file; false when removal failed (an already absent file counts as removed).</summary>
    Task<bool> DeleteWorkoutAsync(string cacheKey, CancellationToken cancellationToken = default);

    /// <summary>Lists the keys of all stored workout files (used to purge files left behind by an interrupted sync); empty when none or unreadable.</summary>
    Task<IReadOnlyList<string>> ListWorkoutKeysAsync(CancellationToken cancellationToken = default);
}
