using System.Collections.Concurrent;
using Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Diagnostics;
using Ccw.Foundation.AppCheck;
using Ccw.Foundation.Telemetry;
using Microsoft.Extensions.Logging;

namespace Ccw.Sports.BoxingTrainer.Adapters.Driven.Features.AppCheck.Infrastructure;

/// <summary>
/// Implements <see cref="IAppCheckPort"/> over Foundation's <see cref="IAppCheckTokenProvider"/> (the platform provider registered by the head, or the no-op
/// default on builds that cannot attest). The first token of a session needs a round trip to Apple or Google and can be slow, so the wait is limited to
/// <see cref="DefaultTokenTimeout"/>: a request must not hang because attestation does. A missing token is never an error here. Every attestation counts
/// against the platform's daily quota, so a forced refresh (asked for after the backend refused a token) is honoured at most once per
/// <see cref="ForcedRefreshInterval"/>; otherwise the cached token is returned, so a backend that keeps refusing tokens cannot make every device attest in a loop.
/// What happened is visible in two places: a debug log line (status and failure category, never the token) and, once per distinct result per session, the
/// consent-gated <see cref="AppTelemetryEvents.AppCheckStatus"/> event, which shows from the app's side which devices cannot attest and why.
/// </summary>
public sealed class AppCheckAdapter(IAppCheckTokenProvider provider, ILogger<AppCheckAdapter> logger, ITelemetry telemetry, TimeSpan? tokenTimeout = null, TimeProvider? timeProvider = null) : IAppCheckPort
{
    /// <summary>How long a request waits for a token before it goes out without one.</summary>
    public static readonly TimeSpan DefaultTokenTimeout = TimeSpan.FromSeconds(10);

    /// <summary>The shortest time between two forced refreshes (each one is an attestation that counts against the platform's quota).</summary>
    public static readonly TimeSpan ForcedRefreshInterval = TimeSpan.FromMinutes(10);

    private static readonly int MaxReasonLength = 60;

    private readonly object _refreshLock = new();
    private readonly ConcurrentDictionary<string, byte> reported = new();
    private readonly TimeProvider clock = timeProvider ?? TimeProvider.System;
    private DateTimeOffset lastForcedRefresh = DateTimeOffset.MinValue;

    /// <inheritdoc />
    public async Task<string?> GetTokenAsync(bool forceRefresh = false, CancellationToken cancellationToken = default)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limit.CancelAfter(tokenTimeout ?? DefaultTokenTimeout);
        try
        {
            var result = await provider.GetTokenAsync(AllowForcedRefresh(forceRefresh), limit.Token).ConfigureAwait(false);
            if (result.HasToken)
            {
                Report(AppTelemetryEvents.AppCheckOutcomeToken, "ok");
                return result.Token;
            }

            logger.LogDebug("No App Check token: {Status} {Reason}", result.Status, result.FailureType);
            Report(AppTelemetryEvents.AppCheckOutcomeUnavailable, result.FailureType ?? result.Status.ToString());
            return null;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogDebug("No App Check token: timed out");
            Report(AppTelemetryEvents.AppCheckOutcomeUnavailable, "timeout");
            return null;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogDebug(ex, "App Check provider threw an unexpected exception");
            Report(AppTelemetryEvents.AppCheckOutcomeUnavailable, ex.GetType().Name);
            return null;
        }
    }

    /// <inheritdoc />
    public void NoteRefused() => Report(AppTelemetryEvents.AppCheckOutcomeRefused, "http_401");

    private bool AllowForcedRefresh(bool forceRefresh)
    {
        if (!forceRefresh)
            return false;

        var now = clock.GetUtcNow();
        lock (_refreshLock)
        {
            if (now - lastForcedRefresh < ForcedRefreshInterval)
                return false;

            lastForcedRefresh = now;
            return true;
        }
    }

    private void Report(string outcome, string reason)
    {
        reason = reason.Length > MaxReasonLength ? reason[..MaxReasonLength] : reason;
        if (!reported.TryAdd(outcome + "/" + reason, 0))
            return;

        try
        {
            telemetry.TrackEvent(AppTelemetryEvents.AppCheckStatus, new Dictionary<string, string>
            {
                [AppTelemetryEvents.Outcome] = outcome,
                [AppTelemetryEvents.Reason] = reason,
            });
        }
        catch (Exception ex)
        {
            logger.LogDebug(ex, "App Check telemetry could not be recorded");
        }
    }
}
