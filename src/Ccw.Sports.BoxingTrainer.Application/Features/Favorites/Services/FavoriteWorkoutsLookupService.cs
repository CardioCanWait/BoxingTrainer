using Ccw.Sports.BoxingTrainer.Application.Features.Favorites.Queries;
using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;

namespace Ccw.Sports.BoxingTrainer.Application.Features.Favorites.Services;

/// <summary>
/// The read side of the favourite workouts (changes are <see cref="FavoriteWorkoutsService"/>): lists the favourites, most recently saved first, or
/// looks one up by its favourite id. Storage problems (<see cref="UserDataStoreException"/>) propagate to the caller. Persistence is the
/// <see cref="IFavoriteWorkoutsPort"/>.
/// </summary>
public sealed class FavoriteWorkoutsLookupService(IFavoriteWorkoutsPort store)
{
    /// <summary>Returns all favourites, most recently saved first.</summary>
    /// <exception cref="UserDataStoreException">The favourites cannot be read.</exception>
    public Task<IReadOnlyList<FavoriteWorkout>> Handle(GetFavoriteWorkoutsQuery query, CancellationToken ct = default) =>
        store.ListAsync(ct);

    /// <summary>Returns the favourite with the given id, or null.</summary>
    /// <exception cref="UserDataStoreException">The favourites cannot be read.</exception>
    public Task<FavoriteWorkout?> Handle(GetFavoriteWorkoutQuery query, CancellationToken ct = default) =>
        store.FindAsync(query.FavoriteId, ct);
}
