namespace Ccw.Sports.BoxingTrainer.Domain.UserData;

/// <summary>Reason a persisted user-data document (preferences, history, favorites) could not be read or written.</summary>
public enum UserDataStoreError
{
    /// <summary>The stored text is not valid JSON or does not match the document shape.</summary>
    Malformed = 1,

    /// <summary>The stored document has no <c>schemaVersion</c>.</summary>
    MissingSchemaVersion = 2,

    /// <summary>The stored <c>schemaVersion</c> is not supported by this build (for example written by a newer app version).</summary>
    UnsupportedSchemaVersion = 3,

    /// <summary>The stored document is well-formed but its content violates the domain invariants or uses unknown values.</summary>
    InvalidContent = 4,

    /// <summary>The storage medium could not be read or written (permissions, disk full, locked file).</summary>
    Unavailable = 5,
}
