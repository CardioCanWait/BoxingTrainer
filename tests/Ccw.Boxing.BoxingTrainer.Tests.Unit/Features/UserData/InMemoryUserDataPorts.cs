using Ccw.Boxing.BoxingTrainer.Domain.UserData;
using Ccw.Boxing.BoxingTrainer.Ports.Contracts.Driven;
using Ccw.Boxing.BoxingTrainer.Primitives.Features.UserData;

namespace Ccw.Boxing.BoxingTrainer.Tests.Unit.Features.UserData;

/// <summary>In-memory <see cref="IUserPreferencesPort"/> for service tests; can be told to fail like a broken store.</summary>
internal sealed class InMemoryUserPreferencesPort : IUserPreferencesPort
{
    public UserPreferences? Stored { get; set; }

    public UserDataStoreException? Failure { get; set; }

    public Task<UserPreferences?> LoadAsync(CancellationToken cancellationToken = default) =>
        Failure is null ? Task.FromResult(Stored) : Task.FromException<UserPreferences?>(Failure);

    public Task SaveAsync(UserPreferences preferences, CancellationToken cancellationToken = default)
    {
        if (Failure is not null)
        {
            return Task.FromException(Failure);
        }

        Stored = preferences;
        return Task.CompletedTask;
    }
}

/// <summary>In-memory <see cref="IWorkoutHistoryPort"/> using the same ordering rules as the real adapter.</summary>
internal sealed class InMemoryWorkoutHistoryPort : IWorkoutHistoryPort
{
    private IReadOnlyList<WorkoutHistoryEntry> _entries = [];

    public Task<IReadOnlyList<WorkoutHistoryEntry>> ListAsync(CancellationToken cancellationToken = default) => Task.FromResult(_entries);

    public Task AppendAsync(WorkoutHistoryEntry entry, CancellationToken cancellationToken = default)
    {
        _entries = PureUserDataCollections.UpsertHistory(_entries, entry);
        return Task.CompletedTask;
    }
}

/// <summary>In-memory <see cref="IFavoriteWorkoutsPort"/> using the same ordering rules as the real adapter.</summary>
internal sealed class InMemoryFavoriteWorkoutsPort : IFavoriteWorkoutsPort
{
    private IReadOnlyList<FavoriteWorkout> _favorites = [];

    public int SaveCalls { get; private set; }

    public Task<IReadOnlyList<FavoriteWorkout>> ListAsync(CancellationToken cancellationToken = default) => Task.FromResult(_favorites);

    public Task<FavoriteWorkout?> FindAsync(string id, CancellationToken cancellationToken = default) =>
        Task.FromResult(_favorites.FirstOrDefault(f => f.Id == id));

    public Task SaveAsync(FavoriteWorkout favorite, CancellationToken cancellationToken = default)
    {
        SaveCalls++;
        _favorites = PureUserDataCollections.UpsertFavorite(_favorites, favorite);
        return Task.CompletedTask;
    }

    public Task<FavoriteWorkout> AddIfPlanAbsentAsync(FavoriteWorkout candidate, CancellationToken cancellationToken = default)
    {
        var (favorites, stored) = PureUserDataCollections.AddFavoriteIfPlanAbsent(_favorites, candidate);
        if (ReferenceEquals(stored, candidate))
        {
            SaveCalls++;
        }

        _favorites = favorites;
        return Task.FromResult(stored);
    }

    public Task<bool> RemoveAsync(string id, CancellationToken cancellationToken = default)
    {
        var had = _favorites.Any(f => f.Id == id);
        _favorites = PureUserDataCollections.RemoveFavorite(_favorites, id);
        return Task.FromResult(had);
    }
}
