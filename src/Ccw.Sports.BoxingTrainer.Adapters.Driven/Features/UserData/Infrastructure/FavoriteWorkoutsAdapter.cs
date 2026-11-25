using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;
using Ccw.Sports.BoxingTrainer.Primitives.Features.UserData;

namespace Ccw.Sports.BoxingTrainer.Adapters.Driven.Features.UserData.Infrastructure;

/// <summary>
/// <see cref="IFavoriteWorkoutsPort"/> over a single JSON file (<c>favorite-workouts.json</c>) in the <see cref="UserDataStorageLocation"/>. Every
/// favourite embeds its complete serialized workout plan (see <see cref="PureFavoriteWorkoutsJson"/>), so it is restored exactly as saved. Ordering,
/// upsert and removal rules come from <see cref="PureUserDataCollections"/>. Fully offline. Register as a singleton.
/// </summary>
public sealed class FavoriteWorkoutsAdapter(UserDataStorageLocation location) : IFavoriteWorkoutsPort
{
    /// <summary>File name of the favourites document.</summary>
    public const string FileName = "favorite-workouts.json";

    private static readonly IReadOnlyList<FavoriteWorkout> Empty = [];

    private readonly JsonDocumentFile _file = new(location.PathOf(FileName));

    /// <inheritdoc />
    public async Task<IReadOnlyList<FavoriteWorkout>> ListAsync(CancellationToken cancellationToken = default) =>
        PureUserDataCollections.OrderFavorites(await _file.ReadAsync(PureFavoriteWorkoutsJson.Deserialize, Empty, cancellationToken).ConfigureAwait(false));

    /// <inheritdoc />
    public async Task<FavoriteWorkout?> FindAsync(string id, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(id);
        return (await ListAsync(cancellationToken).ConfigureAwait(false)).FirstOrDefault(f => f.Id == id);
    }

    /// <inheritdoc />
    public Task SaveAsync(FavoriteWorkout favorite, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(favorite);
        return _file.UpdateAsync(
            PureFavoriteWorkoutsJson.Deserialize,
            Empty,
            current => PureFavoriteWorkoutsJson.Serialize(PureUserDataCollections.UpsertFavorite(current, favorite)),
            cancellationToken);
    }

    /// <inheritdoc />
    public async Task<FavoriteWorkout> AddIfPlanAbsentAsync(FavoriteWorkout candidate, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(candidate);
        var stored = candidate;
        await _file.UpdateAsync(
            PureFavoriteWorkoutsJson.Deserialize,
            Empty,
            current =>
            {
                var (favorites, kept) = PureUserDataCollections.AddFavoriteIfPlanAbsent(current, candidate);
                stored = kept;
                return PureFavoriteWorkoutsJson.Serialize(favorites);
            },
            cancellationToken).ConfigureAwait(false);
        return stored;
    }

    /// <inheritdoc />
    public async Task<FavoriteWorkout?> ReplaceIfUnchangedAsync(FavoriteWorkout expected, FavoriteWorkout replacement, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(expected);
        ArgumentNullException.ThrowIfNull(replacement);
        FavoriteWorkout? stored = null;
        await _file.UpdateAsync(
            PureFavoriteWorkoutsJson.Deserialize,
            Empty,
            current =>
            {
                var (favorites, kept) = PureUserDataCollections.ReplaceFavoriteIfUnchanged(current, expected, replacement);
                stored = kept;
                return PureFavoriteWorkoutsJson.Serialize(favorites);
            },
            cancellationToken).ConfigureAwait(false);
        return stored;
    }

    /// <inheritdoc />
    public async Task<bool> RemoveAsync(string id, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(id);
        var removed = false;
        await _file.UpdateAsync(
            PureFavoriteWorkoutsJson.Deserialize,
            Empty,
            current =>
            {
                removed = current.Any(f => f.Id == id);
                return PureFavoriteWorkoutsJson.Serialize(PureUserDataCollections.RemoveFavorite(current, id));
            },
            cancellationToken).ConfigureAwait(false);
        return removed;
    }
}
