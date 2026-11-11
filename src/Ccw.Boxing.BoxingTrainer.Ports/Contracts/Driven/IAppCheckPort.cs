namespace Ccw.Boxing.BoxingTrainer.Ports.Contracts.Driven;

/// <summary>
/// External boundary to the platform's app attestation (Firebase App Check: Play Integrity on Android, App Attest on iOS, a debug provider in Dev builds).
/// It yields a short-lived token that proves a request comes from the genuine app; adapters of our own backends attach it to their requests. The token is a
/// secret of the request: never log it. Implementations never throw for attestation or network problems; they return null, and callers then send the request
/// without a token and let the backend decide (it may be in log-only mode, or rate limit unattested clients). Only cancellation surfaces as an exception.
/// A forced refresh is a request, not a promise: it may be refused to protect the platform's attestation quota, in which case the current token (or null) is returned.
/// </summary>
public interface IAppCheckPort
{
    /// <summary>
    /// Returns the current App Check token, or null when none is available (unsupported device, attestation failed, no network, or too slow).
    /// </summary>
    /// <param name="forceRefresh">True to skip the cached token, for example after the backend rejected the previous one.</param>
    /// <param name="cancellationToken">Cancels the wait.</param>
    Task<string?> GetTokenAsync(bool forceRefresh = false, CancellationToken cancellationToken = default);

    /// <summary>
    /// Tells the implementation that the backend refused the app (401) although a token (or the lack of one) was handled as well as possible, so it can make the case visible
    /// for diagnostics. It must not throw and must be cheap; callers invoke it on every such refusal.
    /// </summary>
    void NoteRefused();
}
