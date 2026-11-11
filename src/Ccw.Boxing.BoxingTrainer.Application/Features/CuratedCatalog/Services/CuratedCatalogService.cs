using System.Text;
using Ccw.Boxing.BoxingTrainer.Application.Features.CuratedCatalog.Commands;
using Ccw.Boxing.BoxingTrainer.Application.Features.CuratedCatalog.Queries;
using Ccw.Boxing.BoxingTrainer.Application.Features.CuratedCatalog.Results;
using Ccw.Boxing.BoxingTrainer.Domain.Workouts;
using Ccw.Boxing.BoxingTrainer.Ports.Contracts.Driven;
using Ccw.Boxing.BoxingTrainer.Primitives.Features.CuratedCatalog;

namespace Ccw.Boxing.BoxingTrainer.Application.Features.CuratedCatalog.Services;

/// <summary>
/// Use cases of the curated workout catalog. <see cref="Handle(SyncCuratedCatalogCommand, CancellationToken)"/> pulls the remote catalog
/// through <see cref="ICuratedCatalogSourcePort"/>, downloads only workouts that are new or whose version/hash changed, runs each
/// download through <see cref="PureCuratedWorkoutValidator"/> and only then stores it via <see cref="ICuratedWorkoutCachePort"/>; workouts
/// removed from the catalog are dropped from the cache. The cached index lists exactly the workouts that are stored and valid, so a failed
/// or refused download never replaces a good cached version. Network and content problems never throw (they surface in the result), which
/// keeps launch non-blocking and the app fully usable offline. <see cref="Handle(GetCuratedWorkoutsQuery, CancellationToken)"/> serves the
/// cache only and re-validates what it reads, so a corrupted file is skipped instead of failing the screen. Concurrent syncs are serialized.
/// </summary>
public sealed class CuratedCatalogService(ICuratedCatalogSourcePort source, ICuratedWorkoutCachePort cache)
{
    private readonly SemaphoreSlim _syncGate = new(1, 1);

    /// <summary>Synchronizes the offline cache with the remote catalog.</summary>
    public async Task<CuratedCatalogSyncResult> Handle(SyncCuratedCatalogCommand command, CancellationToken ct = default)
    {
        await _syncGate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            return await SyncAsync(ct).ConfigureAwait(false);
        }
        finally
        {
            _syncGate.Release();
        }
    }

    /// <summary>Returns the curated workouts stored on this device, in catalog order.</summary>
    public async Task<IReadOnlyList<CuratedWorkout>> Handle(GetCuratedWorkoutsQuery query, CancellationToken ct = default)
    {
        var index = await ReadIndexAsync(ct).ConfigureAwait(false);
        var workouts = new List<CuratedWorkout>();
        if (index is null)
        {
            return workouts;
        }

        foreach (var entry in index.Entries)
        {
            var bytes = await cache.ReadWorkoutAsync(entry.CacheKey, ct).ConfigureAwait(false);
            if (bytes is null)
            {
                continue;
            }

            var validation = PureCuratedWorkoutValidator.Validate(entry, bytes);
            if (validation.Plan is not null)
            {
                workouts.Add(new CuratedWorkout(validation.Plan, entry.Version));
            }
        }

        return workouts;
    }

    private async Task<CuratedCatalogSyncResult> SyncAsync(CancellationToken ct)
    {
        var catalogBytes = await source.FetchCatalogAsync(ct).ConfigureAwait(false);
        if (catalogBytes is null)
        {
            return CuratedCatalogSyncResult.Untouched(CuratedCatalogSyncOutcome.Offline);
        }

        CuratedCatalogManifest remote;
        try
        {
            remote = PureCuratedCatalogJson.Deserialize(catalogBytes);
        }
        catch (CuratedCatalogException ex)
        {
            return CuratedCatalogSyncResult.Untouched(CuratedCatalogSyncOutcome.CatalogRejected, ex.Message);
        }

        var cached = await ReadIndexAsync(ct).ConfigureAwait(false);
        if (cached is not null && remote.CatalogVersion < cached.CatalogVersion)
        {
            return CuratedCatalogSyncResult.Untouched(
                CuratedCatalogSyncOutcome.StaleCatalogIgnored,
                $"Remote catalog version {remote.CatalogVersion} is older than cached version {cached.CatalogVersion}.");
        }

        var cachedById = (cached?.Entries ?? []).ToDictionary(e => e.Id, StringComparer.Ordinal);
        var effective = new List<CuratedCatalogEntry>();
        var problems = new List<string>();
        int added = 0, updated = 0;

        foreach (var entry in remote.Entries)
        {
            cachedById.TryGetValue(entry.Id, out var existing);
            if (existing is not null && existing.Version == entry.Version && existing.Sha256 == entry.Sha256 && existing.Path == entry.Path
                && await IsStoredIntactAsync(entry, ct).ConfigureAwait(false))
            {
                effective.Add(entry);
                continue;
            }

            if (await TryDownloadAsync(entry, problems, ct).ConfigureAwait(false))
            {
                effective.Add(entry);
                if (existing is null)
                {
                    added++;
                }
                else
                {
                    updated++;
                }
            }
            else if (existing is not null)
            {
                effective.Add(existing);
            }
        }

        var index = new CuratedCatalogManifest(remote.CatalogVersion, effective);
        var indexBytes = Encoding.UTF8.GetBytes(PureCuratedCatalogJson.Serialize(index));
        if (!await cache.WriteIndexAsync(indexBytes, ct).ConfigureAwait(false))
        {
            // The old index and the files it references are untouched, so the previous cache keeps working.
            problems.Add("The cache index could not be stored; the previous cache stays in force.");
            return new CuratedCatalogSyncResult(CuratedCatalogSyncOutcome.CacheWriteFailed, 0, 0, 0, problems);
        }

        // The new index is committed; only now are files it no longer references safe to delete (best effort).
        var live = effective.Select(e => e.CacheKey).ToHashSet(StringComparer.Ordinal);
        var stale = (await cache.ListWorkoutKeysAsync(ct).ConfigureAwait(false))
            .Concat(cachedById.Values.Select(e => e.CacheKey))
            .Where(key => !live.Contains(key))
            .Distinct(StringComparer.Ordinal);
        foreach (var key in stale)
        {
            await cache.DeleteWorkoutAsync(key, ct).ConfigureAwait(false);
        }

        var effectiveIds = effective.Select(e => e.Id).ToHashSet(StringComparer.Ordinal);
        var removed = cachedById.Keys.Count(id => !effectiveIds.Contains(id));
        return new CuratedCatalogSyncResult(CuratedCatalogSyncOutcome.Synced, added, updated, removed, problems);
    }

    /// <summary>A cached workout that went missing or corrupt on disk is treated as not cached, so the next sync repairs it.</summary>
    private async Task<bool> IsStoredIntactAsync(CuratedCatalogEntry entry, CancellationToken ct)
    {
        var bytes = await cache.ReadWorkoutAsync(entry.CacheKey, ct).ConfigureAwait(false);
        return bytes is not null && PureCuratedWorkoutValidator.Validate(entry, bytes).IsValid;
    }

    private async Task<bool> TryDownloadAsync(CuratedCatalogEntry entry, List<string> problems, CancellationToken ct)
    {
        var bytes = await source.FetchWorkoutAsync(entry.Path, ct).ConfigureAwait(false);
        if (bytes is null)
        {
            problems.Add($"'{entry.Id}': download failed.");
            return false;
        }

        var validation = PureCuratedWorkoutValidator.Validate(entry, bytes);
        if (!validation.IsValid)
        {
            problems.Add(validation.Message!);
            return false;
        }

        if (!await cache.WriteWorkoutAsync(entry.CacheKey, bytes, ct).ConfigureAwait(false))
        {
            problems.Add($"'{entry.Id}': could not be stored in the cache.");
            return false;
        }

        return true;
    }

    private async Task<CuratedCatalogManifest?> ReadIndexAsync(CancellationToken ct)
    {
        var bytes = await cache.ReadIndexAsync(ct).ConfigureAwait(false);
        if (bytes is null)
        {
            return null;
        }

        try
        {
            return PureCuratedCatalogJson.Deserialize(bytes);
        }
        catch (CuratedCatalogException)
        {
            return null;
        }
    }
}
