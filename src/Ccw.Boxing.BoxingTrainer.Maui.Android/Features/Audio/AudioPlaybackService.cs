using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using Ccw.Boxing.BoxingTrainer.Maui.Android.Features.Widgets.Infrastructure;

[assembly: UsesPermission(global::Android.Manifest.Permission.WakeLock)]
[assembly: UsesPermission(global::Android.Manifest.Permission.ForegroundService)]
[assembly: UsesPermission("android.permission.FOREGROUND_SERVICE_MEDIA_PLAYBACK")]

namespace Ccw.Boxing.BoxingTrainer.Maui.Android.Features.Audio;

/// <summary>
/// Foreground service of type <c>mediaPlayback</c> that exists only to keep the app process running, and visibly so, while a workout speaks with the
/// screen locked or the app in the background. It plays nothing itself: <see cref="AndroidAudioPlayerAdapter"/> does, in the same process.
/// Started and stopped by <see cref="AndroidAudioSessionAdapter"/>. The notification is low priority, ongoing, localized and opens the app when tapped.
/// </summary>
[Service(Exported = false, ForegroundServiceType = ForegroundService.TypeMediaPlayback)]
public sealed class AudioPlaybackService : Service
{
    private const string ChannelId = "ccw_workout_audio";
    private const int NotificationId = 7101;

    /// <inheritdoc />
    public override IBinder? OnBind(Intent? intent) => null;

    /// <inheritdoc />
    public override StartCommandResult OnStartCommand(Intent? intent, StartCommandFlags flags, int startId)
    {
        var notification = BuildNotification();
        if (OperatingSystem.IsAndroidVersionAtLeast(29))
        {
            StartForeground(NotificationId, notification, ForegroundService.TypeMediaPlayback);
        }
        else
        {
            StartForeground(NotificationId, notification);
        }

        // The workout engine restarts the session when needed; a system-killed service must not come back on its own with no workout running.
        return StartCommandResult.NotSticky;
    }

    private Notification BuildNotification()
    {
        if (OperatingSystem.IsAndroidVersionAtLeast(26))
        {
            using var manager = (NotificationManager)GetSystemService(NotificationService)!;
            using var channel = new NotificationChannel(
                ChannelId,
                WidgetAndroidResources.GetString(this, "audio_session_channel_name"),
                NotificationImportance.Low);
            manager.CreateNotificationChannel(channel);
        }

        var launch = PackageManager?.GetLaunchIntentForPackage(PackageName!);
        var contentIntent = launch is null
            ? null
            : PendingIntent.GetActivity(this, 0, launch, PendingIntentFlags.Immutable | PendingIntentFlags.UpdateCurrent);
        var builder = OperatingSystem.IsAndroidVersionAtLeast(26)
            ? new Notification.Builder(this, ChannelId)
            : new Notification.Builder(this);
        var smallIcon = WidgetAndroidResources.Resolve(this, "ic_stat_alert", "drawable");
        if (smallIcon > 0)
        {
            builder.SetSmallIcon(smallIcon);
        }

        return builder
            .SetContentTitle(WidgetAndroidResources.GetString(this, "audio_session_notification_title"))!
            .SetContentText(WidgetAndroidResources.GetString(this, "audio_session_notification_text"))!
            .SetOngoing(true)!
            .SetContentIntent(contentIntent)!
            .Build()!;
    }
}
