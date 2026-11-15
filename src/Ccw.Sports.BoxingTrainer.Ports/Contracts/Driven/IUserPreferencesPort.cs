using Ccw.Sports.BoxingTrainer.Domain.UserData;

namespace Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;

/// <summary>
/// External boundary to the on-device store of the user's <see cref="UserPreferences"/>. Fully offline: no account or remote database is involved.
/// The store holds at most one preferences document. Failures (unreadable file, unsupported schema written by a newer app, I/O errors) surface as
/// <see cref="UserDataStoreException"/>; a failed read never overwrites the stored data, and a write never destroys a document of a newer schema version; a corrupt document is moved aside to a <c>.corrupt</c> copy before being replaced.
/// </summary>
public interface IUserPreferencesPort
{
    /// <summary>Returns the stored preferences, or null when the user never saved any.</summary>
    /// <exception cref="UserDataStoreException">The stored document cannot be read.</exception>
    Task<UserPreferences?> LoadAsync(CancellationToken cancellationToken = default);

    /// <summary>Replaces the stored preferences with <paramref name="preferences"/>.</summary>
    /// <exception cref="UserDataStoreException">The store cannot be written, or holds a document of a newer schema version that this build must not overwrite.</exception>
    Task SaveAsync(UserPreferences preferences, CancellationToken cancellationToken = default);
}
