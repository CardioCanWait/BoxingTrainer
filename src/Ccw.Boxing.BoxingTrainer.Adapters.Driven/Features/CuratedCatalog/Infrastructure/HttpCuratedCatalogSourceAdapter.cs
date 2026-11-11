using Ccw.Boxing.BoxingTrainer.Ports.Contracts.Driven;
using Ccw.Boxing.BoxingTrainer.Primitives.Features.CuratedCatalog;
using Microsoft.Extensions.Logging;

namespace Ccw.Boxing.BoxingTrainer.Adapters.Driven.Features.CuratedCatalog.Infrastructure;

/// <summary>
/// Implements <see cref="ICuratedCatalogSourcePort"/> over HTTPS against the static BoxingTrainer-Data site (Cloudflare Pages,
/// <see cref="DefaultBaseAddress"/>): <c>catalog.json</c> at its root and workout files at the relative paths the catalog lists.
/// Every failure of the network path (no connection, DNS, TLS, timeout, non-success status including any redirect, oversized body)
/// is logged at debug level and returned as <c>null</c>, so the caller silently keeps its offline cache; only cancellation requested
/// by the caller propagates. Bodies are read with a hard size limit so a misbehaving server cannot exhaust memory. The HttpClient is
/// supplied (and owned) by the composition root, which sets the base address and request timeout and disables automatic redirects, so a response can never
/// send the client to another origin; the content is public static data, so no
/// credentials or App Check tokens are sent (an attestation would add launch latency and hand a token to a server that cannot verify it).
/// </summary>
public sealed class HttpCuratedCatalogSourceAdapter(HttpClient http, ILogger<HttpCuratedCatalogSourceAdapter> logger) : ICuratedCatalogSourcePort
{
    /// <summary>Production location of the curated workout repository.</summary>
    public static readonly Uri DefaultBaseAddress = new("https://boxingtrainer-data.pages.dev/");

    /// <summary>Largest accepted catalog document in bytes.</summary>
    public const int MaxCatalogBytes = 1024 * 1024;

    private const string CatalogPath = "catalog.json";

    /// <inheritdoc />
    public Task<byte[]?> FetchCatalogAsync(CancellationToken cancellationToken = default) =>
        GetAsync(CatalogPath, MaxCatalogBytes, cancellationToken);

    /// <inheritdoc />
    public Task<byte[]?> FetchWorkoutAsync(string relativePath, CancellationToken cancellationToken = default) =>
        GetAsync(relativePath, CuratedCatalogEntry.MaxSizeBytes, cancellationToken);

    private async Task<byte[]?> GetAsync(string relativePath, int maxBytes, CancellationToken ct)
    {
        try
        {
            var baseAddress = http.BaseAddress ?? throw new InvalidOperationException("The HttpClient has no BaseAddress.");
            var target = new Uri(baseAddress, relativePath);
            if (!string.Equals(target.Host, baseAddress.Host, StringComparison.OrdinalIgnoreCase) || target.Scheme != baseAddress.Scheme || target.Port != baseAddress.Port)
            {
                logger.LogDebug("Refused curated catalog path that leaves the data host: {Path}", relativePath);
                return null;
            }

            // HttpClient.Timeout stops applying once the headers have arrived (ResponseHeadersRead), so the same limit is armed here to cover the body read too.
            using var limit = CancellationTokenSource.CreateLinkedTokenSource(ct);
            if (http.Timeout != Timeout.InfiniteTimeSpan)
            {
                limit.CancelAfter(http.Timeout);
            }

            using var response = await http.GetAsync(target, HttpCompletionOption.ResponseHeadersRead, limit.Token).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                // Redirects are not followed (the composition root disables them), so a 3xx arrives here as a refusal and nothing leaves the data host.
                logger.LogDebug("Curated catalog request {Path} failed with {Status}", relativePath, (int)response.StatusCode);
                return null;
            }

            if (response.Content.Headers.ContentLength > maxBytes)
            {
                logger.LogDebug("Curated catalog response {Path} is larger than {Max} bytes", relativePath, maxBytes);
                return null;
            }

            return await ReadLimitedAsync(response, maxBytes, limit.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            logger.LogDebug("Curated catalog request {Path} timed out", relativePath);
            return null;
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException or UriFormatException)
        {
            logger.LogDebug(ex, "Curated catalog request {Path} failed", relativePath);
            return null;
        }
    }

    private static async Task<byte[]?> ReadLimitedAsync(HttpResponseMessage response, int maxBytes, CancellationToken ct)
    {
        await using var stream = await response.Content.ReadAsStreamAsync(ct).ConfigureAwait(false);
        using var buffer = new MemoryStream();
        var chunk = new byte[16 * 1024];
        int read;
        while ((read = await stream.ReadAsync(chunk, ct).ConfigureAwait(false)) > 0)
        {
            if (buffer.Length + read > maxBytes)
            {
                return null;
            }

            buffer.Write(chunk, 0, read);
        }

        return buffer.ToArray();
    }
}
