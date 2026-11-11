namespace Ccw.Boxing.BoxingTrainer.Domain.UserData;

/// <summary>
/// The single failure type of the local user-data store. The JSON schema readers raise it for unreadable documents and the file-backed adapters
/// raise it for I/O problems, so callers (Application services, ultimately the UI) handle one type and use <see cref="Error"/> to react, for
/// example by offering an app update for <see cref="UserDataStoreError.UnsupportedSchemaVersion"/>. A failing read never causes the stored
/// file to be overwritten: the data stays on disk for a newer app version or for manual recovery.
/// </summary>
public sealed class UserDataStoreException : Exception
{
    /// <summary>Creates the exception.</summary>
    public UserDataStoreException(UserDataStoreError error, string message, Exception? innerException = null)
        : base(message, innerException)
    {
        Error = error;
    }

    /// <summary>Machine-readable reason.</summary>
    public UserDataStoreError Error { get; }
}
