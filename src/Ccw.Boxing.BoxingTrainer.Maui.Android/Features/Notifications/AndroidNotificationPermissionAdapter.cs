using Application = global::Android.App.Application;
using Android.App;
using AndroidX.Core.App;
using Ccw.Foundation.Notifications;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Storage;

namespace Ccw.Boxing.BoxingTrainer.Maui.Android.Features.Notifications;

/// <summary>
/// Reads Android's app and alert-channel settings and requests POST_NOTIFICATIONS through MAUI.
/// Implements Foundation's permission boundary without Shiny.Notifications or Google Play Services;
/// a local request marker distinguishes a fresh installation from a previously declined prompt.
/// </summary>
public sealed class AndroidNotificationPermissionAdapter : INotificationPermission
{
    private const string RequestedKey = "ccw_notifications_permission_requested";

    /// <inheritdoc />
    public async Task<NotificationPermissionStatus> GetStatusAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (OperatingSystem.IsAndroidVersionAtLeast(33)
            && await Permissions.CheckStatusAsync<Permissions.PostNotifications>().ConfigureAwait(false) != PermissionStatus.Granted)
        {
            return Preferences.Default.Get(RequestedKey, false)
                || Permissions.ShouldShowRationale<Permissions.PostNotifications>()
                ? NotificationPermissionStatus.Denied
                : NotificationPermissionStatus.NotDetermined;
        }

        var context = Application.Context;
        using var manager = NotificationManagerCompat.From(context)
            ?? throw new InvalidOperationException("Android notifications are unavailable.");
        if (!manager.AreNotificationsEnabled())
            return NotificationPermissionStatus.Denied;
        if (OperatingSystem.IsAndroidVersionAtLeast(26))
        {
            using var native = (NotificationManager)context.GetSystemService(global::Android.Content.Context.NotificationService)!;
            using var channel = native.GetNotificationChannel(AndroidNotificationChannel.Id);
            if (channel?.Importance == NotificationImportance.None)
                return NotificationPermissionStatus.Denied;
        }
        return NotificationPermissionStatus.Granted;
    }

    /// <inheritdoc />
    public async Task<NotificationPermissionStatus> RequestAsync(CancellationToken cancellationToken = default)
    {
        var status = await GetStatusAsync(cancellationToken).ConfigureAwait(false);
        if (status != NotificationPermissionStatus.NotDetermined)
            return status;

        await MainThread.InvokeOnMainThreadAsync(async () =>
        {
            cancellationToken.ThrowIfCancellationRequested();
            await Permissions.RequestAsync<Permissions.PostNotifications>();
            Preferences.Default.Set(RequestedKey, true);
        }).ConfigureAwait(false);
        return await GetStatusAsync(cancellationToken).ConfigureAwait(false);
    }
}
