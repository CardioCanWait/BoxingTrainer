using Ccw.Foundation.Logging.Abstractions;
using Ccw.Sports.BoxingTrainer.Application.Features.Favorites.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Favorites.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Planning.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Planning.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services;
using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Workouts;

namespace Ccw.Sports.BoxingTrainer.Application.Features.Favorites.Services;

/// <summary>
/// The use cases of the favourite workouts: listing them (most recently saved first), looking one up by its favourite id, saving and removing. Saving stores the
/// complete plan (so it can be repeated exactly) under a new favourite id stamped with the current time; a plan that is already a favourite (same plan id) is not
/// duplicated, even when saves overlap, because the store decides atomically, and the existing favourite is returned. A favourite of the old repetitive style
/// (see <see cref="PureWorkoutStyle"/>) is planned again with the same shape the first time it is read: it keeps its id, name and saved time, gets the new plan,
/// which leaves out the techniques the user excludes, and is stored once. When it cannot be planned the old one is returned unchanged and the failure is logged;
/// when only storing fails, the new plan is returned and the next read tries again. Storage problems (<see cref="UserDataStoreException"/>) of reading, saving and
/// removing propagate to the caller. Persistence is the <see cref="IFavoriteWorkoutsPort"/>.
/// </summary>
public sealed class FavoriteWorkoutsService(
    IFavoriteWorkoutsPort store, TimeProvider time, WorkoutPlanningService planning, UserPreferencesService preferences, IAppLogger logger)
{
    private const string LogCategory = "Favorites";

    /// <summary>Returns all favourites, most recently saved first.</summary>
    /// <exception cref="UserDataStoreException">The favourites cannot be read.</exception>
    public async Task<IReadOnlyList<FavoriteWorkout>> Handle(GetFavoriteWorkoutsQuery query, CancellationToken ct = default)
    {
        var favorites = await store.ListAsync(ct).ConfigureAwait(false);
        if (!favorites.Any(favorite => PureWorkoutStyle.NeedsUpgrade(favorite.Plan)))
        {
            return favorites;
        }

        var current = new List<FavoriteWorkout>(favorites.Count);
        foreach (var favorite in favorites)
        {
            if (await UpgradedAsync(favorite, ct).ConfigureAwait(false) is { } upgraded)
            {
                current.Add(upgraded);
            }
        }

        return current;
    }

    /// <summary>Returns the favourite with the given id, or null.</summary>
    /// <exception cref="UserDataStoreException">The favourites cannot be read.</exception>
    public async Task<FavoriteWorkout?> Handle(GetFavoriteWorkoutQuery query, CancellationToken ct = default)
    {
        var favorite = await store.FindAsync(query.FavoriteId, ct).ConfigureAwait(false);
        return favorite is null ? null : await UpgradedAsync(favorite, ct).ConfigureAwait(false);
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

    /// <summary>
    /// The favourite in today's style; the favourite itself when it already is or cannot be planned again; what another read stored when that one was quicker;
    /// null when it was removed meanwhile.
    /// </summary>
    private async Task<FavoriteWorkout?> UpgradedAsync(FavoriteWorkout favorite, CancellationToken ct)
    {
        if (!PureWorkoutStyle.NeedsUpgrade(favorite.Plan))
        {
            return favorite;
        }

        FavoriteWorkout rebuilt;
        try
        {
            var excluded = (await preferences.Handle(new GetUserPreferencesQuery(), ct).ConfigureAwait(false)).ExcludedTechniqueIds;
            var request = PureWorkoutStyle.RebuildRequest(favorite.Plan, favorite.Id, excluded);
            var planned = planning.Handle(new PlanWorkoutQuery(request, PureWorkoutStyle.RebuiltId(favorite.Plan))).Plan;
            rebuilt = new FavoriteWorkout(favorite.Id, favorite.SavedAt, PureWorkoutStyle.KeepShape(planned, favorite.Plan), favorite.Name);
        }
        catch (Exception exception) when (exception is DomainValidationException or UserDataStoreException)
        {
            logger.Error(LogCategory, $"Saved workout '{favorite.Id}' could not be rebuilt; it stays as it was.", exception);
            return favorite;
        }

        try
        {
            return await store.ReplaceIfUnchangedAsync(favorite, rebuilt, ct).ConfigureAwait(false);
        }
        catch (UserDataStoreException exception)
        {
            logger.Error(LogCategory, $"Rebuilt workout '{favorite.Id}' could not be stored.", exception);
            return rebuilt;
        }
    }
}
