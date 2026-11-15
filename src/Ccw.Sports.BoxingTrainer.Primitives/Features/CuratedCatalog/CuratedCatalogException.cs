namespace Ccw.Sports.BoxingTrainer.Primitives.Features.CuratedCatalog;

/// <summary>Reason a catalog document could not be read.</summary>
public enum CuratedCatalogError
{
    /// <summary>The text is not valid JSON or does not match the document shape.</summary>
    Malformed = 1,

    /// <summary>The document has no <c>schemaVersion</c>.</summary>
    MissingSchemaVersion = 2,

    /// <summary>The <c>schemaVersion</c> is not supported by this build.</summary>
    UnsupportedSchemaVersion = 3,

    /// <summary>The document is well-formed but an entry is invalid (blank id, unsafe path, bad hash, duplicate id).</summary>
    InvalidContent = 4,
}

/// <summary>
/// Raised by <see cref="PureCuratedCatalogJson"/> and <see cref="CuratedCatalogEntry"/> when catalog content cannot be accepted.
/// The sync use case catches this single type and keeps serving the previously cached workouts.
/// </summary>
public sealed class CuratedCatalogException : Exception
{
    /// <summary>Creates the exception.</summary>
    public CuratedCatalogException(CuratedCatalogError error, string message, Exception? innerException = null)
        : base(message, innerException)
    {
        Error = error;
    }

    /// <summary>Machine-readable reason.</summary>
    public CuratedCatalogError Error { get; }
}
