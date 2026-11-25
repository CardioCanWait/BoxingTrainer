using Ccw.Sports.BoxingTrainer.Domain.UserData;

namespace Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;

/// <summary>
/// External boundary to the on-device collection of the user's <see cref="FavoriteWorkout"/>s. Each favourite keeps the complete serialized
/// workout plan, so it is restored exactly as it was saved. Fully offline. Failures surface as <see cref="UserDataStoreException"/>; a failed read
/// never overwrites the stored data, and a write never destroys a document of a newer schema version; a corrupt document is moved aside to a <c>.corrupt</c> copy before being replaced.
/// </summary>
public interface IFavoriteWorkoutsPort
{
    /// <summary>Returns all favourites, most recently saved first (ties broken by id); an empty list when there are none.</summary>
    /// <exception cref="UserDataStoreException">The stored favourites cannot be read.</exception>
    Task<IReadOnlyList<FavoriteWorkout>> ListAsync(CancellationToken cancellationToken = default);

    /// <summary>Returns the favourite with the given id, or null when there is none.</summary>
    /// <exception cref="UserDataStoreException">The stored favourites cannot be read.</exception>
    Task<FavoriteWorkout?> FindAsync(string id, CancellationToken cancellationToken = default);

    /// <summary>Adds the favourite, or replaces the stored one with the same id.</summary>
    /// <exception cref="UserDataStoreException">The store cannot be written, or holds a document of a newer schema version that this build must not overwrite.</exception>
    Task SaveAsync(FavoriteWorkout favorite, CancellationToken cancellationToken = default);

    /// <summary>
    /// Atomically stores <paramref name="candidate"/> unless a favourite for the same workout (same <c>Plan.Id</c>) already exists, and returns the favourite
    /// that is stored afterwards: the existing one (unchanged) or the candidate. Overlapping calls for the same workout therefore cannot create duplicates.
    /// </summary>
    /// <exception cref="UserDataStoreException">The store cannot be read or written, or holds a document of a newer schema version that this build must not overwrite.</exception>
    Task<FavoriteWorkout> AddIfPlanAbsentAsync(FavoriteWorkout candidate, CancellationToken cancellationToken = default);

    /// <summary>
    /// Atomically stores <paramref name="replacement"/> in place of the favourite with the id of <paramref name="expected"/>, but only while that one is still
    /// equal to <paramref name="expected"/>. Returns the favourite stored under that id afterwards (the replacement, or whatever another caller stored there in
    /// the meantime), or null, storing nothing, when there is none. A change can therefore neither undo another change nor bring back a removed favourite.
    /// </summary>
    /// <exception cref="UserDataStoreException">The store cannot be read or written, or holds a document of a newer schema version that this build must not overwrite.</exception>
    Task<FavoriteWorkout?> ReplaceIfUnchangedAsync(FavoriteWorkout expected, FavoriteWorkout replacement, CancellationToken cancellationToken = default);

    /// <summary>Removes the favourite with the given id; false when there was none.</summary>
    /// <exception cref="UserDataStoreException">The store cannot be written, or holds a document of a newer schema version that this build must not overwrite.</exception>
    Task<bool> RemoveAsync(string id, CancellationToken cancellationToken = default);
}
