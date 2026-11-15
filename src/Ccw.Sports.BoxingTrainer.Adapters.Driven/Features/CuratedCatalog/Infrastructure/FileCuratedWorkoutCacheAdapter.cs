using Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;
using Microsoft.Extensions.Logging;

namespace Ccw.Sports.BoxingTrainer.Adapters.Driven.Features.CuratedCatalog.Infrastructure;

/// <summary>
/// Implements <see cref="ICuratedWorkoutCachePort"/> on the device file system under a root directory chosen by the composition root
/// (the app data folder, which the OS keeps between launches): <c>index.json</c> plus <c>workouts/&lt;cacheKey&gt;.json</c>.
/// Writes go to a temporary file in the same directory and replace the target with a single move, so a crash or power loss never leaves
/// a half-written file under the real name. Cache keys come from the catalog and are only accepted when they consist of letters, digits,
/// '-' and '_', so no key can address a path outside the workouts folder. IO problems (missing files, permissions, full disk) are logged
/// at debug level and surface as null/false, as the port promises; only cancellation propagates.
/// </summary>
public sealed class FileCuratedWorkoutCacheAdapter(string rootDirectory, ILogger<FileCuratedWorkoutCacheAdapter> logger) : ICuratedWorkoutCachePort
{
    private const string IndexFileName = "index.json";
    private const string WorkoutsFolder = "workouts";
    private const string Extension = ".json";
    private const string TempSuffix = ".tmp";

    /// <summary>Largest cached file read back into memory (matches the download limits), so a damaged oversized file cannot exhaust memory.</summary>
    private const long MaxFileBytes = 1024 * 1024;

    private readonly string _workoutsDirectory = Path.Combine(rootDirectory, WorkoutsFolder);

    /// <inheritdoc />
    public Task<byte[]?> ReadIndexAsync(CancellationToken cancellationToken = default) =>
        ReadAsync(Path.Combine(rootDirectory, IndexFileName), cancellationToken);

    /// <inheritdoc />
    public Task<bool> WriteIndexAsync(byte[] content, CancellationToken cancellationToken = default) =>
        WriteAsync(Path.Combine(rootDirectory, IndexFileName), content, cancellationToken);

    /// <inheritdoc />
    public Task<byte[]?> ReadWorkoutAsync(string cacheKey, CancellationToken cancellationToken = default) =>
        IsSafeKey(cacheKey) ? ReadAsync(WorkoutPath(cacheKey), cancellationToken) : Task.FromResult<byte[]?>(null);

    /// <inheritdoc />
    public Task<bool> WriteWorkoutAsync(string cacheKey, byte[] content, CancellationToken cancellationToken = default) =>
        IsSafeKey(cacheKey) ? WriteAsync(WorkoutPath(cacheKey), content, cancellationToken) : Task.FromResult(false);

    /// <inheritdoc />
    public Task<bool> DeleteWorkoutAsync(string cacheKey, CancellationToken cancellationToken = default)
    {
        if (!IsSafeKey(cacheKey))
        {
            return Task.FromResult(false);
        }

        try
        {
            File.Delete(WorkoutPath(cacheKey));
            File.Delete(WorkoutPath(cacheKey) + TempSuffix);
            return Task.FromResult(true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            logger.LogDebug(ex, "Could not delete cached curated workout {Key}", cacheKey);
            return Task.FromResult(false);
        }
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<string>> ListWorkoutKeysAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            if (!Directory.Exists(_workoutsDirectory))
            {
                return Task.FromResult<IReadOnlyList<string>>([]);
            }

            // Listing is the cache's maintenance point (the sync calls it after committing a new index, when no write is in flight):
            // temporary files left by an interrupted write are removed here and are never reported as committed workouts.
            foreach (var leftover in Directory.EnumerateFiles(_workoutsDirectory, "*" + TempSuffix))
            {
                TryDelete(leftover);
            }

            IReadOnlyList<string> keys = Directory.EnumerateFiles(_workoutsDirectory)
                .Select(Path.GetFileName)
                .Select(name => name!)
                .Where(name => name.EndsWith(Extension, StringComparison.Ordinal))
                .Select(name => name[..^Extension.Length])
                .Where(IsSafeKey)
                .ToList();
            return Task.FromResult(keys);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            logger.LogDebug(ex, "Could not list cached curated workouts");
            return Task.FromResult<IReadOnlyList<string>>([]);
        }
    }

    private string WorkoutPath(string cacheKey) => Path.Combine(_workoutsDirectory, cacheKey + Extension);

    private static bool IsSafeKey(string key) =>
        !string.IsNullOrEmpty(key) && key.Length <= 160 && char.IsAsciiLetterOrDigit(key[0]) && key.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_');

    private async Task<byte[]?> ReadAsync(string path, CancellationToken ct)
    {
        try
        {
            var info = new FileInfo(path);
            if (!info.Exists || info.Length > MaxFileBytes)
            {
                return null;
            }

            return await File.ReadAllBytesAsync(path, ct).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            logger.LogDebug(ex, "Could not read cached curated file {File}", Path.GetFileName(path));
            return null;
        }
    }

    private async Task<bool> WriteAsync(string path, byte[] content, CancellationToken ct)
    {
        var temp = path + TempSuffix;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            await File.WriteAllBytesAsync(temp, content, ct).ConfigureAwait(false);
            File.Move(temp, path, overwrite: true);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            logger.LogDebug(ex, "Could not store cached curated file {File}", Path.GetFileName(path));
            TryDelete(temp);
            return false;
        }
        catch (OperationCanceledException)
        {
            TryDelete(temp);
            throw;
        }
    }

    private static void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Best effort: a leftover temp file is listed and purged by the next sync.
        }
    }
}
