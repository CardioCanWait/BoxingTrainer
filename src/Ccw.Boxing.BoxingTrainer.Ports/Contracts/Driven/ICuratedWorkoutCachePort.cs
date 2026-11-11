namespace Ccw.Boxing.BoxingTrainer.Ports.Contracts.Driven;

/// <summary>
/// External boundary to the on-device store of curated workouts, which keeps them usable offline: one index document (the catalog
/// describing what is cached) plus one file per workout id. Workout ids are validated safe names (letters, digits, '-' and '_').
/// Implementations never throw for missing, unreadable or corrupt data or for failed writes: reads return null, writes and deletes return
/// false. A write replaces the previous content atomically, so a crash never leaves a half-written file readable. Only cancellation
/// surfaces as an exception.
/// </summary>
public interface ICuratedWorkoutCachePort
{
    /// <summary>Reads the cached index document; null when none exists or it cannot be read.</summary>
    Task<byte[]?> ReadIndexAsync(CancellationToken cancellationToken = default);

    /// <summary>Replaces the cached index document; false when it could not be stored.</summary>
    Task<bool> WriteIndexAsync(byte[] content, CancellationToken cancellationToken = default);

    /// <summary>Reads one cached workout file; null when absent or unreadable.</summary>
    Task<byte[]?> ReadWorkoutAsync(string workoutId, CancellationToken cancellationToken = default);

    /// <summary>Stores one workout file; false when it could not be stored.</summary>
    Task<bool> WriteWorkoutAsync(string workoutId, byte[] content, CancellationToken cancellationToken = default);

    /// <summary>Removes one cached workout file; false when removal failed (an already absent file counts as removed).</summary>
    Task<bool> DeleteWorkoutAsync(string workoutId, CancellationToken cancellationToken = default);
}
