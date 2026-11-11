namespace Ccw.Boxing.BoxingTrainer.Primitives.Features.Diagnostics;

/// <summary>
/// Domain-neutral telemetry event and parameter names (Firebase-safe), emitted by Application
/// services through Foundation's ITelemetry. Foundation's own events live in TelemetryEvents.
/// </summary>
public static class AppTelemetryEvents
{
    /// <summary>
    /// How App Check fared on this device, reported once per distinct result per app session to keep the volume low (consent gating applies as for every event);
    /// carries <c>outcome</c> (<c>token</c>: a token was obtained; <c>unavailable</c>: none could be obtained; <c>refused</c>: the backend answered 401 even with a fresh token)
    /// and <c>reason</c> (a short, token-free failure category such as an exception type name, or the platform's reason). It shows, from the app's side, which devices cannot attest and why.
    /// </summary>
    public const string AppCheckStatus = "app_check_status";

    /// <summary><see cref="AppCheckStatus"/> outcome: a token was obtained.</summary>
    public const string AppCheckOutcomeToken = "token";

    /// <summary><see cref="AppCheckStatus"/> outcome: no token could be obtained.</summary>
    public const string AppCheckOutcomeUnavailable = "unavailable";

    /// <summary><see cref="AppCheckStatus"/> outcome: the backend refused the app (401) although a fresh token was tried.</summary>
    public const string AppCheckOutcomeRefused = "refused";

    /// <summary>Common telemetry parameter: outcome.</summary>
    public const string Outcome = "outcome";

    /// <summary>Common telemetry parameter: reason.</summary>
    public const string Reason = "reason";
}
