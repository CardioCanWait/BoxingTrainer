namespace Ccw.Sports.BoxingTrainer.Primitives.Features.CuratedCatalog;

/// <summary>
/// Validation of the strings a remote catalog controls before they are used to build a download URL or a cache file
/// name: a path must be a plain relative forward-slash path to a <c>.json</c> file made of ASCII letters, digits, '-', '_', '.' and '/'
/// (so no scheme, port, query, percent-encoding, backslash or control character) with no empty or dot segments, and a hash must be 64 lowercase hex digits. This keeps a malicious or broken catalog from
/// steering the client to another host or out of the cache directory.
/// </summary>
internal static class PureCuratedCatalogPaths
{
    /// <summary>Longest accepted workout id.</summary>
    public const int MaxIdLength = 64;

    /// <summary>
    /// A workout id doubles as the cache key and file name, so it is limited to ASCII letters, digits, underscore and hyphen
    /// (first character a letter or digit): no separators, dots or control characters can reach the file system.
    /// </summary>
    public static string RequireSafeId(string? id)
    {
        if (string.IsNullOrEmpty(id)
            || id.Length > MaxIdLength
            || !char.IsAsciiLetterOrDigit(id[0])
            || !id.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_'))
        {
            throw new CuratedCatalogException(
                CuratedCatalogError.InvalidContent,
                $"Workout id must be 1-{MaxIdLength} ASCII letters, digits, '-' or '_' and start with a letter or digit.");
        }

        return id;
    }

    public static string RequireSafeRelativePath(string? path, string entryId)
    {
        if (string.IsNullOrWhiteSpace(path)
            || path.StartsWith('/')
            || !path.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_' or '.' or '/')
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
