using Ccw.Boxing.BoxingTrainer.Domain.UserData;

namespace Ccw.Boxing.BoxingTrainer.Ports.Contracts.Driven;

/// <summary>
/// External boundary to the on-device log of finished workout sessions (<see cref="WorkoutHistoryEntry"/>). Fully offline.
/// Entries are identified by <see cref="WorkoutHistoryEntry.Id"/>. Failures surface as <see cref="UserDataStoreException"/>; a failed read never
/// overwrites the stored data, and a write never destroys a document of a newer schema version; a corrupt document is moved aside to a <c>.corrupt</c> copy before being replaced.
/// </summary>
public interface IWorkoutHistoryPort
{
    /// <summary>Returns all entries, newest first (by completion time, ties broken by id for a stable order); an empty list when there are none.</summary>
    /// <exception cref="UserDataStoreException">The stored history cannot be read.</exception>
    Task<IReadOnlyList<WorkoutHistoryEntry>> ListAsync(CancellationToken cancellationToken = default);

    /// <summary>Adds the entry, or replaces the stored entry with the same id, so recording the same session twice is idempotent.</summary>
    /// <exception cref="UserDataStoreException">The store cannot be written, or holds a document of a newer schema version that this build must not overwrite.</exception>
    Task AppendAsync(WorkoutHistoryEntry entry, CancellationToken cancellationToken = default);
}
