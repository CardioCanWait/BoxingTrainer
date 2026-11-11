using Ccw.Boxing.BoxingTrainer.Application.Features.Favorites.Commands;
using Ccw.Boxing.BoxingTrainer.Domain.UserData;
using Ccw.Boxing.BoxingTrainer.Ports.Contracts.Driven;

namespace Ccw.Boxing.BoxingTrainer.Application.Features.Favorites.Services;

/// <summary>
/// The write side of the favourite workouts (reading is <see cref="FavoriteWorkoutsLookupService"/>). Saving stores the complete plan (so it can be repeated exactly) under a new favourite id stamped
/// with the current time; a plan that is already a favourite (same plan id) is not duplicated and the existing favourite is returned. Storage
/// problems (<see cref="UserDataStoreException"/>) propagate to the caller. Persistence is the <see cref="IFavoriteWorkoutsPort"/>.
/// </summary>
public sealed class FavoriteWorkoutsService(IFavoriteWorkoutsPort store, TimeProvider time)
{
    /// <summary>Saves the plan as a favourite and returns it (or the existing favourite of the same plan).</summary>
    /// <exception cref="UserDataStoreException">The favourites cannot be read or stored.</exception>
    public async Task<FavoriteWorkout> Handle(SaveFavoriteWorkoutCommand command, CancellationToken ct = default)
    {
        var existing = (await store.ListAsync(ct).ConfigureAwait(false)).FirstOrDefault(f => f.Plan.Id == command.Plan.Id);
        if (existing is not null)
        {
            return existing;
        }

        var favorite = new FavoriteWorkout(Guid.NewGuid().ToString("N"), time.GetUtcNow(), command.Plan, command.Name);
        await store.SaveAsync(favorite, ct).ConfigureAwait(false);
        return favorite;
    }

    /// <summary>Removes the favourite; false when there was none with that id.</summary>
    /// <exception cref="UserDataStoreException">The favourites cannot be stored.</exception>
    public Task<bool> Handle(RemoveFavoriteWorkoutCommand command, CancellationToken ct = default) =>
        store.RemoveAsync(command.FavoriteId, ct);

}
