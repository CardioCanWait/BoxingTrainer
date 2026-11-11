using Ccw.Boxing.BoxingTrainer.Domain.UserData;

namespace Ccw.Boxing.BoxingTrainer.Primitives.Features.UserData;

/// <summary>
/// Deterministic list transformations of the history and favourites stores: upsert by id, remove by id, and the canonical ordering
/// (newest first, ties broken by ordinal id) that the ports promise. Kept here so the file-backed adapters only do I/O.
/// </summary>
public static class PureUserDataCollections
{
    /// <summary>Returns <paramref name="existing"/> with <paramref name="entry"/> added or replacing the entry of the same id, newest first.</summary>
    public static IReadOnlyList<WorkoutHistoryEntry> UpsertHistory(IEnumerable<WorkoutHistoryEntry> existing, WorkoutHistoryEntry entry)
    {
        ArgumentNullException.ThrowIfNull(existing);
        ArgumentNullException.ThrowIfNull(entry);
        return existing
            .Where(e => e.Id != entry.Id)
            .Append(entry)
            .OrderByDescending(e => e.CompletedAt)
            .ThenBy(e => e.Id, StringComparer.Ordinal)
            .ToList();
    }

    /// <summary>Returns the history in the canonical newest-first order.</summary>
    public static IReadOnlyList<WorkoutHistoryEntry> OrderHistory(IEnumerable<WorkoutHistoryEntry> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);
        return entries
            .OrderByDescending(e => e.CompletedAt)
            .ThenBy(e => e.Id, StringComparer.Ordinal)
            .ToList();
    }

    /// <summary>Returns <paramref name="existing"/> with <paramref name="favorite"/> added or replacing the favourite of the same id, most recently saved first.</summary>
    public static IReadOnlyList<FavoriteWorkout> UpsertFavorite(IEnumerable<FavoriteWorkout> existing, FavoriteWorkout favorite)
    {
        ArgumentNullException.ThrowIfNull(existing);
        ArgumentNullException.ThrowIfNull(favorite);
        return OrderFavorites(existing.Where(f => f.Id != favorite.Id).Append(favorite));
    }

    /// <summary>Returns <paramref name="existing"/> without the favourite of the given id, preserving the canonical order.</summary>
    public static IReadOnlyList<FavoriteWorkout> RemoveFavorite(IEnumerable<FavoriteWorkout> existing, string id)
    {
        ArgumentNullException.ThrowIfNull(existing);
        ArgumentNullException.ThrowIfNull(id);
        return OrderFavorites(existing.Where(f => f.Id != id));
    }

    /// <summary>Returns the favourites in the canonical most-recently-saved-first order.</summary>
    public static IReadOnlyList<FavoriteWorkout> OrderFavorites(IEnumerable<FavoriteWorkout> favorites)
    {
        ArgumentNullException.ThrowIfNull(favorites);
        return favorites
            .OrderByDescending(f => f.SavedAt)
            .ThenBy(f => f.Id, StringComparer.Ordinal)
            .ToList();
    }
}
