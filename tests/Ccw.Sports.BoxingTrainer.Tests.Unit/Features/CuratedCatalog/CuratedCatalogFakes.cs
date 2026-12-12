using Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.CuratedCatalog;

/// <summary>In-memory remote repository: a catalog document plus workout files by path; setting <see cref="Online"/> false makes every fetch return null.</summary>
internal sealed class FakeCatalogSource : ICuratedCatalogSourcePort
{
    public bool Online { get; set; } = true;

    public byte[]? Catalog { get; set; }

    public Dictionary<string, byte[]> Files { get; } = new();

    public List<string> FetchedPaths { get; } = [];

    public Task<byte[]?> FetchCatalogAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(Online ? Catalog : null);

    public Task<byte[]?> FetchWorkoutAsync(string relativePath, CancellationToken cancellationToken = default)
    {
        FetchedPaths.Add(relativePath);
        return Task.FromResult(Online && Files.TryGetValue(relativePath, out var bytes) ? bytes : null);
    }
}

/// <summary>In-memory cache with switchable write failure.</summary>
internal sealed class InMemoryCuratedCache : ICuratedWorkoutCachePort
{
    public byte[]? Index { get; set; }

    public Dictionary<string, byte[]> Workouts { get; } = new();

    public bool FailWrites { get; set; }

    public bool FailIndexWrites { get; set; }

    /// <summary>When set, reading the catalog index fails like an unavailable cache.</summary>
    public Exception? ReadFailure { get; set; }

    /// <summary>When set, runs before the index is written (used to simulate cancellation at that point).</summary>
    public Action? BeforeIndexWrite { get; set; }

    public Task<byte[]?> ReadIndexAsync(CancellationToken cancellationToken = default) =>
        ReadFailure is null ? Task.FromResult(Index) : Task.FromException<byte[]?>(ReadFailure);

    public Task<bool> WriteIndexAsync(byte[] content, CancellationToken cancellationToken = default)
    {
        BeforeIndexWrite?.Invoke();
        cancellationToken.ThrowIfCancellationRequested();
        if (FailWrites || FailIndexWrites)
        {
            return Task.FromResult(false);
        }

        Index = content;
        return Task.FromResult(true);
    }

    public Task<byte[]?> ReadWorkoutAsync(string workoutId, CancellationToken cancellationToken = default) =>
        Task.FromResult(Workouts.TryGetValue(workoutId, out var bytes) ? bytes : null);

    public Task<bool> WriteWorkoutAsync(string workoutId, byte[] content, CancellationToken cancellationToken = default)
    {
        if (FailWrites)
        {
            return Task.FromResult(false);
        }

        Workouts[workoutId] = content;
        return Task.FromResult(true);
    }

    public Task<bool> DeleteWorkoutAsync(string workoutId, CancellationToken cancellationToken = default)
    {
        Workouts.Remove(workoutId);
        return Task.FromResult(true);
    }

    public Task<IReadOnlyList<string>> ListWorkoutKeysAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<string>>([.. Workouts.Keys]);
}
