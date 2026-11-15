namespace Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;

/// <summary>
/// External boundary to the remote static data repository (BoxingTrainer-Data on Cloudflare Pages) that publishes the curated workout catalog.
/// Both calls return the raw response bytes so integrity (size, SHA-256) is verified by the caller before anything is parsed or cached.
/// Implementations never throw for network, HTTP-status or timeout problems; they return null and the caller falls back to its offline cache.
/// Only cancellation surfaces as an exception. Paths are validated relative paths taken from the catalog; the implementation resolves them
/// against the catalog location and must not follow them to another host.
/// </summary>
public interface ICuratedCatalogSourcePort
{
    /// <summary>Downloads <c>catalog.json</c>; null when it is unavailable (offline, server error, timeout).</summary>
    /// <param name="cancellationToken">Cancels the download.</param>
    Task<byte[]?> FetchCatalogAsync(CancellationToken cancellationToken = default);

    /// <summary>Downloads one workout file; null when it is unavailable.</summary>
    /// <param name="relativePath">Forward-slash path relative to the catalog location, as listed in the catalog.</param>
    /// <param name="cancellationToken">Cancels the download.</param>
    Task<byte[]?> FetchWorkoutAsync(string relativePath, CancellationToken cancellationToken = default);
}
