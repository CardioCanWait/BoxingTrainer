namespace Ccw.Boxing.BoxingTrainer.Primitives.Features.CuratedCatalog;

/// <summary>
/// Validation of the strings a remote catalog controls before they are used to build a download URL or a cache file
/// name: a path must be a plain relative forward-slash path to a <c>.json</c> file (no scheme, no leading slash, no
/// backslash, no dot segments), and a hash must be 64 lowercase hex digits. This keeps a malicious or broken catalog from
/// steering the client to another host or out of the cache directory.
/// </summary>
internal static class PureCuratedCatalogPaths
{
    public static string RequireSafeRelativePath(string? path, string entryId)
    {
        if (string.IsNullOrWhiteSpace(path)
            || path.StartsWith('/')
            || path.Contains('\\')
            || path.Contains(':')
            || path.Contains('?')
            || path.Contains('#')
            || path.Any(char.IsControl)
            || !path.EndsWith(".json", StringComparison.Ordinal)
            || path.Split('/').Any(segment => segment.Length == 0 || segment is "." or ".."))
        {
            throw new CuratedCatalogException(CuratedCatalogError.InvalidContent, $"Entry '{entryId}': path is not a safe relative .json path.");
        }

        return path;
    }

    public static string RequireSha256(string? sha256, string entryId)
    {
        if (sha256 is null || sha256.Length != 64 || !sha256.All(c => c is (>= '0' and <= '9') or (>= 'a' and <= 'f')))
        {
            throw new CuratedCatalogException(CuratedCatalogError.InvalidContent, $"Entry '{entryId}': sha256 must be 64 lowercase hex digits.");
        }

        return sha256;
    }
}
