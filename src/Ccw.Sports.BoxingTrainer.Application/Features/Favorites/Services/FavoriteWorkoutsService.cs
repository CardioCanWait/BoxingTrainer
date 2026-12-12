using Ccw.Sports.BoxingTrainer.Application.Features.Favorites.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Favorites.Queries;
using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;

namespace Ccw.Sports.BoxingTrainer.Application.Features.Favorites.Services;

/// <summary>
/// The use cases of the favourite workouts: listing them (most recently saved first), looking one up by its favourite id, saving and removing. Saving stores the
/// complete plan (so it can be repeated exactly) under a new favourite id stamped with the current time; a plan that is already a favorite (same plan content) is not
/// duplicated, even when saves overlap, because the store decides atomically, and the existing favourite is returned. Reads return the stored snapshots unchanged.
/// Storage problems (<see cref="UserDataStoreException"/>) of reading, saving and removing propagate to the caller. Persistence is the <see cref="IFavoriteWorkoutsPort"/>.
/// </summary>
public sealed class FavoriteWorkoutsService(IFavoriteWorkoutsPort store, TimeProvider time)
{
    /// <summary>Returns all favourites, most recently saved first.</summary>
    /// <exception cref="UserDataStoreException">The favourites cannot be read.</exception>
    public async Task<IReadOnlyList<FavoriteWorkout>> Handle(GetFavoriteWorkoutsQuery query, CancellationToken ct = default)
    {
        return await store.ListAsync(ct).ConfigureAwait(false);
    }

    /// <summary>Returns the favourite with the given id, or null.</summary>
    /// <exception cref="UserDataStoreException">The favourites cannot be read.</exception>
    public async Task<FavoriteWorkout?> Handle(GetFavoriteWorkoutQuery query, CancellationToken ct = default)
    {
        return await store.FindAsync(query.FavoriteId, ct).ConfigureAwait(false);
    }

    /// <summary>Saves the plan as a favourite and returns it (or the existing favourite of the same plan).</summary>
    /// <exception cref="UserDataStoreException">The favourites cannot be read or stored.</exception>
    public async Task<FavoriteWorkout> Handle(SaveFavoriteWorkoutCommand command, CancellationToken ct = default)
    {
        var candidate = new FavoriteWorkout(Guid.NewGuid().ToString("N"), time.GetUtcNow(), command.Plan, command.Name);
        return await store.AddIfPlanAbsentAsync(candidate, ct).ConfigureAwait(false);
    }

    /// <summary>Removes the favourite; false when there was none with that id.</summary>
    /// <exception cref="UserDataStoreException">The favourites cannot be stored.</exception>
    public Task<bool> Handle(RemoveFavoriteWorkoutCommand command, CancellationToken ct = default) =>
        store.RemoveAsync(command.FavoriteId, ct);

}
