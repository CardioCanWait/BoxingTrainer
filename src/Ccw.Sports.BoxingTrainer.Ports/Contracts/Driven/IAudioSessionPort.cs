namespace Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;

/// <summary>
/// External boundary that keeps the app able to speak while the screen is locked or the app is in the background. The workout engine begins
/// a session when a workout starts and ends it when the workout finishes or is abandoned; between the two the platform adapter holds whatever
/// the operating system requires to keep the process and audio output alive (a foreground service on Android, an active playback audio session
/// on iOS). <see cref="IAudioPlayerPort"/> works without a session, but may then be stopped by the system as soon as the app leaves the foreground.
/// Beginning an active session and ending an inactive one are both harmless no-ops.
/// </summary>
public interface IAudioSessionPort
{
    /// <summary>
    /// Whether the platform currently reports music or other audio from another app as active. This is a best-effort system signal: it can miss some
    /// playback sources and may include this app's playback on platforms that expose only system-wide activity. Warm-up and cool-down breathing reminders are suppressed
    /// whenever this property is true or no session is available.
    /// </summary>
    bool IsExternalAudioPlaying { get; }

    /// <summary>Starts keeping the app alive for audio. Completes when the platform confirmed it.</summary>
    Task BeginAsync(CancellationToken cancellationToken);

    /// <summary>Releases everything <see cref="BeginAsync"/> took, including audio focus, so other apps get their volume back.</summary>
    Task EndAsync(CancellationToken cancellationToken);
}
