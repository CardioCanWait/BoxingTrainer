using Ccw.Sports.BoxingTrainer.Domain.Execution;
using Ccw.Sports.BoxingTrainer.Domain.UserData;

namespace Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;

/// <summary>
/// External boundary to the on-device slot that holds the checkpoint of the workout in progress, so a workout cut short by
/// the app being killed can be offered again. Exactly one checkpoint exists at a time: saving replaces it, clearing removes
/// it, and an absent or unreadable slot loads as null (a corrupt slot must not block starting a new workout). Fully offline.
/// Failures to write surface as <see cref="UserDataStoreException"/>; the execution runtime treats them as non-fatal.
/// </summary>
public interface IWorkoutCheckpointPort
{
    /// <summary>Loads the stored checkpoint, or null when there is none.</summary>
    /// <exception cref="UserDataStoreException">The slot cannot be read at all (storage unavailable).</exception>
    Task<WorkoutCheckpoint?> LoadAsync(CancellationToken cancellationToken = default);

    /// <summary>Stores the checkpoint, replacing any previous one.</summary>
    /// <exception cref="UserDataStoreException">The slot cannot be written.</exception>
    Task SaveAsync(WorkoutCheckpoint checkpoint, CancellationToken cancellationToken = default);

    /// <summary>Removes the stored checkpoint; does nothing when there is none.</summary>
    /// <exception cref="UserDataStoreException">The slot cannot be cleared.</exception>
    Task ClearAsync(CancellationToken cancellationToken = default);
}
