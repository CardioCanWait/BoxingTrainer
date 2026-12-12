using Ccw.Foundation.Logging.Abstractions;
using Ccw.Sports.BoxingTrainer.Application.Features.Favorites.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Planning.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services;
using Ccw.Sports.BoxingTrainer.Domain.Planning;
using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Domain.Validation;
using Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;
using Ccw.Sports.BoxingTrainer.Primitives.Features.UserData;
using NSubstitute;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.UserData;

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

/// <summary>Builds the favourite workouts service over fakes.</summary>
internal static class TestFavoriteWorkouts
{
    public static FavoriteWorkoutsService Service(
        IFavoriteWorkoutsPort port, TimeProvider? time = null, IUserPreferencesPort? preferences = null, IAppLogger? logger = null) =>
        new(port, time ?? TimeProvider.System, new WorkoutPlanningService(new WorkoutPlanner(), new WorkoutValidator()),
            new UserPreferencesService(preferences ?? new InMemoryUserPreferencesPort()), logger ?? Substitute.For<IAppLogger>());
}

/// <summary>In-memory <see cref="IFavoriteWorkoutsPort"/> using the same ordering rules as the real adapter.</summary>
internal sealed class InMemoryFavoriteWorkoutsPort : IFavoriteWorkoutsPort
{
    private IReadOnlyList<FavoriteWorkout> _favorites = [];

    public int SaveCalls { get; private set; }

    /// <summary>When set, saving and replacing fail like a broken store.</summary>
    public UserDataStoreException? SaveFailure { get; set; }

    /// <summary>When set, listing favorites fails like an unavailable store.</summary>
    public UserDataStoreException? ReadFailure { get; set; }

    /// <summary>Runs just before a replacement, to act as another caller who got in between.</summary>
    public Action? BeforeReplace { get; set; }

    public Task<IReadOnlyList<FavoriteWorkout>> ListAsync(CancellationToken cancellationToken = default) =>
        ReadFailure is null ? Task.FromResult(_favorites) : Task.FromException<IReadOnlyList<FavoriteWorkout>>(ReadFailure);

    public Task<FavoriteWorkout?> FindAsync(string id, CancellationToken cancellationToken = default) =>
        Task.FromResult(_favorites.FirstOrDefault(f => f.Id == id));

    public Task SaveAsync(FavoriteWorkout favorite, CancellationToken cancellationToken = default)
    {
        if (SaveFailure is not null)
        {
            return Task.FromException(SaveFailure);
        }

        SaveCalls++;
        _favorites = PureUserDataCollections.UpsertFavorite(_favorites, favorite);
        return Task.CompletedTask;
    }

    public Task<FavoriteWorkout> AddIfPlanAbsentAsync(FavoriteWorkout candidate, CancellationToken cancellationToken = default)
    {
        if (SaveFailure is not null)
        {
            return Task.FromException<FavoriteWorkout>(SaveFailure);
        }

        var (favorites, stored) = PureUserDataCollections.AddFavoriteIfPlanAbsent(_favorites, candidate);
        if (ReferenceEquals(stored, candidate))
        {
            SaveCalls++;
        }

        _favorites = favorites;
        return Task.FromResult(stored);
    }

    public Task<FavoriteWorkout?> ReplaceIfUnchangedAsync(FavoriteWorkout expected, FavoriteWorkout replacement, CancellationToken cancellationToken = default)
    {
        if (SaveFailure is not null)
        {
            return Task.FromException<FavoriteWorkout?>(SaveFailure);
        }

        BeforeReplace?.Invoke();
        var (favorites, stored) = PureUserDataCollections.ReplaceFavoriteIfUnchanged(_favorites, expected, replacement);
        if (ReferenceEquals(stored, replacement))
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
