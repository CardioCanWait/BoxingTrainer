using Ccw.Sports.BoxingTrainer.Domain.Execution;
using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;
using Ccw.Sports.BoxingTrainer.Primitives.Features.UserData;

namespace Ccw.Sports.BoxingTrainer.Adapters.Driven.Features.UserData.Infrastructure;

/// <summary>
/// <see cref="IWorkoutCheckpointPort"/> over a single JSON file (<c>workout-checkpoint.json</c>) in the <see cref="UserDataStorageLocation"/>.
/// Serialization and schema versioning are done by <see cref="PureWorkoutCheckpointJson"/>; this class only does the file I/O through
/// <see cref="JsonDocumentFile"/>. Clearing writes the empty-slot document instead of deleting the file, so every change is one atomic replace.
/// A slot whose content cannot be understood (corrupt, invalid, or written by a newer app version) loads as null so it can never block starting a
/// workout; the next save replaces it. A slot that cannot be read at all (I/O or access failure) throws <see cref="UserDataStoreException"/> with
/// <see cref="UserDataStoreError.Unavailable"/>. Fully offline. Register as a singleton: it owns the lock that serialises access to its file.
/// </summary>
public sealed class WorkoutCheckpointAdapter(UserDataStorageLocation location) : IWorkoutCheckpointPort
{
    /// <summary>File name of the checkpoint document.</summary>
    public const string FileName = "workout-checkpoint.json";

    private readonly JsonDocumentFile _file = new(location.PathOf(FileName));

    /// <inheritdoc />
    public async Task<WorkoutCheckpoint?> LoadAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await _file.ReadAsync<WorkoutCheckpoint?>(PureWorkoutCheckpointJson.Deserialize, null, cancellationToken).ConfigureAwait(false);
        }
        catch (UserDataStoreException ex) when (ex.Error != UserDataStoreError.Unavailable)
        {
            // Unreadable content (corrupt, invalid, or written by a newer schema) is "nothing to recover"; a store that cannot be read at all is
            // reported to the caller, so an existing interrupted workout is never mistaken for an empty slot.
            return null;
        }
    }

    /// <inheritdoc />
    public Task SaveAsync(WorkoutCheckpoint checkpoint, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(checkpoint);
        return Replace(PureWorkoutCheckpointJson.Serialize(checkpoint), cancellationToken);
    }

    /// <inheritdoc />
    public Task ClearAsync(CancellationToken cancellationToken = default) => Replace(PureWorkoutCheckpointJson.SerializeEmpty(), cancellationToken);

    private Task Replace(string json, CancellationToken cancellationToken) =>
        _file.UpdateAsync<WorkoutCheckpoint?>(PureWorkoutCheckpointJson.Deserialize, null, _ => json, cancellationToken);
}
