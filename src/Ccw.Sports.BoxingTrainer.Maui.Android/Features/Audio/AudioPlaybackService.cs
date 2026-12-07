using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;

[assembly: UsesPermission(global::Android.Manifest.Permission.WakeLock)]
[assembly: UsesPermission(global::Android.Manifest.Permission.ForegroundService)]
[assembly: UsesPermission("android.permission.FOREGROUND_SERVICE_MEDIA_PLAYBACK")]

namespace Ccw.Sports.BoxingTrainer.Maui.Android.Features.Audio;

/// <summary>
/// Foreground service of type <c>mediaPlayback</c> that exists only to keep the app process running, and visibly so, while a workout speaks with the
/// screen locked or the app in the background. It plays nothing itself: <see cref="AndroidAudioPlayerAdapter"/> does, in the same process.
/// Started and stopped by <see cref="AndroidAudioSessionAdapter"/>; when Android reports explicit task removal, it signals that adapter so the
/// execution engine saves its checkpoint and ends this session. The notification is low priority, ongoing, localized and opens the app when tapped.
/// </summary>
[Service(Exported = false, ForegroundServiceType = ForegroundService.TypeMediaPlayback)]
public sealed class AudioPlaybackService : Service
{
    private const string ChannelId = "ccw_workout_audio";
    private const int NotificationId = 7101;
    private static int _taskRemoved;

    /// <summary>Raised when the user explicitly removes the app task from Recents.</summary>
    internal static event EventHandler? TaskRemoved;

    /// <summary>Allows a new workout session to start its foreground service after a previous task dismissal.</summary>
    internal static void PrepareForSession() => Volatile.Write(ref _taskRemoved, 0);

    /// <inheritdoc />
    public override IBinder? OnBind(Intent? intent) => null;

    /// <inheritdoc />
    public override StartCommandResult OnStartCommand(Intent? intent, StartCommandFlags flags, int startId)
    {
        if (Volatile.Read(ref _taskRemoved) != 0)
        {
            StopSelf(startId);
            return StartCommandResult.NotSticky;
        }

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

    /// <inheritdoc />
    public override void OnTaskRemoved(Intent? rootIntent)
    {
        Volatile.Write(ref _taskRemoved, 1);
        try
        {
            TaskRemoved?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception exception)
        {
            global::Android.Util.Log.Error(nameof(AudioPlaybackService), exception.ToString());
        }
        finally
        {
            StopSelf();
            base.OnTaskRemoved(rootIntent);
        }
    }

    /// <summary>Looks the string up by name in the running package (store and environment flavours generate different resource ids); the name itself when missing so a gap is visible.</summary>
    private string GetResourceString(string name)
    {
        var id = Resources?.GetIdentifier(name, "string", PackageName) ?? 0;
        return id <= 0 ? name : GetString(id) ?? name;
    }

    private Notification BuildNotification()
    {
        if (OperatingSystem.IsAndroidVersionAtLeast(26))
        {
            using var manager = (NotificationManager)GetSystemService(NotificationService)!;
            using var channel = new NotificationChannel(
                ChannelId,
                GetResourceString("audio_session_channel_name"),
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
        var smallIcon = Resources?.GetIdentifier("ic_stat_alert", "drawable", PackageName) ?? 0;
        builder.SetSmallIcon(smallIcon > 0 ? smallIcon : global::Android.Resource.Drawable.IcMediaPlay);

        return builder
            .SetContentTitle(GetResourceString("audio_session_notification_title"))!
            .SetContentText(GetResourceString("audio_session_notification_text"))!
            .SetOngoing(true)!
            .SetContentIntent(contentIntent)!
            .Build()!;
    }
}
