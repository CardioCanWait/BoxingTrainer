using Ccw.Sports.BoxingTrainer.Domain.UserData;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.UserData;

/// <summary>
/// Deterministic list transformations of the history and favourites stores: upsert by id, remove by id, and the canonical ordering
/// (newest first, ties broken by ordinal id) that the ports promise. Kept here so the file-backed adapters only do I/O.
/// </summary>
public static class PureUserDataCollections
{
    /// <summary>Maximum number of the newest history entries that retain full plan snapshots.</summary>
    public const int HistoryPlanSnapshotLimit = 100;

    /// <summary>Keeps all history records while retaining snapshots only for the newest <paramref name="maximumSnapshots"/> entries.</summary>
    public static IReadOnlyList<WorkoutHistoryEntry> LimitHistoryPlanSnapshots(IEnumerable<WorkoutHistoryEntry> entries, int maximumSnapshots = HistoryPlanSnapshotLimit)
    {
        ArgumentNullException.ThrowIfNull(entries);
        if (maximumSnapshots < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maximumSnapshots));
        }

        var snapshotsKept = 0;
        return OrderHistory(entries).Select(entry =>
        {
            if (entry.Plan is null || snapshotsKept++ < maximumSnapshots)
            {
                return entry;
            }

            return new WorkoutHistoryEntry(entry.Id, entry.CompletedAt, entry.Sport, entry.Objective, entry.Duration, entry.Status,
                entry.PaceAdjustments, entry.WorkoutPlanId, entry.FinalPacePercent);
        }).ToList();
    }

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

    /// <summary>
    /// Adds <paramref name="candidate"/> unless a favourite with the exact same plan content is present. Returns the resulting list in canonical
    /// order and the favourite that represents the plan afterwards (the existing one, or the candidate).
    /// </summary>
    public static (IReadOnlyList<FavoriteWorkout> Favorites, FavoriteWorkout Stored) AddFavoriteIfPlanAbsent(IEnumerable<FavoriteWorkout> existing, FavoriteWorkout candidate)
    {
        ArgumentNullException.ThrowIfNull(existing);
        ArgumentNullException.ThrowIfNull(candidate);
        var list = existing.ToList();
        var present = list.FirstOrDefault(f => f.Plan == candidate.Plan);
        return present is not null ? (OrderFavorites(list), present) : (UpsertFavorite(list, candidate), candidate);
    }

    /// <summary>
    /// Puts <paramref name="replacement"/> in place of the favourite with the id of <paramref name="expected"/> while that one still equals
    /// <paramref name="expected"/>; nothing is added otherwise. Returns the resulting list in canonical order and the favourite stored under that id afterwards,
    /// or null when there is none.
    /// </summary>
    public static (IReadOnlyList<FavoriteWorkout> Favorites, FavoriteWorkout? Stored) ReplaceFavoriteIfUnchanged(
        IEnumerable<FavoriteWorkout> existing, FavoriteWorkout expected, FavoriteWorkout replacement)
    {
        ArgumentNullException.ThrowIfNull(existing);
        ArgumentNullException.ThrowIfNull(expected);
        ArgumentNullException.ThrowIfNull(replacement);
        var list = existing.ToList();
        var present = list.FirstOrDefault(f => f.Id == expected.Id);
        return present is not null && present.Equals(expected) ? (UpsertFavorite(list, replacement), replacement) : (OrderFavorites(list), present);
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
