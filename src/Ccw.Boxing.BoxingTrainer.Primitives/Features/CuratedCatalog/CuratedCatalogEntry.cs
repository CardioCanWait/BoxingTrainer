namespace Ccw.Boxing.BoxingTrainer.Primitives.Features.CuratedCatalog;

/// <summary>
/// One curated workout announced by the remote catalog: its stable workout id, a monotonically increasing content
/// <see cref="Version"/> (a higher version than the cached one means "download again"), the path of the workout JSON
/// relative to the catalog location, and the SHA-256 and byte size of that file so a download can be verified before
/// it is cached. Immutable and validated; produced by <see cref="PureCuratedCatalogJson"/> and consumed by the sync use case
/// and <see cref="PureCuratedWorkoutValidator"/>.
/// </summary>
public sealed record CuratedCatalogEntry
{
    /// <summary>Largest workout file the client accepts (1 MiB); curated workouts are small documents.</summary>
    public const int MaxSizeBytes = 1024 * 1024;

    /// <summary>Creates a validated entry.</summary>
    /// <exception cref="CuratedCatalogException">A value is blank, out of range or an unsafe path.</exception>
    public CuratedCatalogEntry(string id, int version, string path, string sha256, long sizeBytes)
    {
        Id = PureCuratedCatalogPaths.RequireSafeId(id);
        Version = version >= 1
            ? version
            : throw Invalid($"Entry '{Id}': version must be at least 1.");
        Path = PureCuratedCatalogPaths.RequireSafeRelativePath(path, Id);
        Sha256 = PureCuratedCatalogPaths.RequireSha256(sha256, Id);
        SizeBytes = sizeBytes is >= 1 and <= MaxSizeBytes
            ? sizeBytes
            : throw Invalid($"Entry '{Id}': sizeBytes must be between 1 and {MaxSizeBytes}.");
    }

    /// <summary>Workout identifier; equals the id inside the workout file.</summary>
    public string Id { get; }

    /// <summary>Content version, starting at 1.</summary>
    public int Version { get; }

    /// <summary>Forward-slash path of the workout JSON relative to the catalog document.</summary>
    public string Path { get; }

    /// <summary>Lowercase hexadecimal SHA-256 of the workout file bytes.</summary>
    public string Sha256 { get; }

    /// <summary>Size of the workout file in bytes.</summary>
    public long SizeBytes { get; }

    /// <summary>
    /// Name under which the on-device cache stores this exact content: id, version and the start of the hash. Different content
    /// always gets a different key, so a newer download never overwrites the file the committed cache index still points to; it is
    /// built only from validated characters, so it is a safe file name.
    /// </summary>
    public string CacheKey => $"{Id}-v{Version}-{Sha256[..16]}";

    private static CuratedCatalogException Invalid(string message) => new(CuratedCatalogError.InvalidContent, message);
}
