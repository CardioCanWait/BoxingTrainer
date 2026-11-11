using Application = global::Android.App.Application;
using Android.App;
using Android.Content;
using AndroidX.Core.App;
using Ccw.Foundation.Notifications;

namespace Ccw.Boxing.BoxingTrainer.Maui.Android.Features.Notifications;

/// <summary>
/// Posts immediate Foundation alerts through Android's notification APIs. Foundation's stable platform IDs
/// replace alerts for the same rule; immutable, per-rule launch intents retain independent tap routes.
/// Refused permissions are reported as failures so the engine never records an undelivered alert as fired.
/// </summary>
public sealed class AndroidNotificationPresenterAdapter(
    INotificationPermission permission,
    NotificationOptions options) : INotificationPresenter
{
    /// <inheritdoc />
    public async Task PresentAsync(NotificationRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        cancellationToken.ThrowIfCancellationRequested();
        AndroidNotificationChannel.EnsureCreated(options);
        if (await permission.GetStatusAsync(cancellationToken).ConfigureAwait(false) != NotificationPermissionStatus.Granted)
            throw new InvalidOperationException("Android alert notifications are disabled.");

        var context = Application.Context;
        using var intent = context.PackageManager!.GetLaunchIntentForPackage(context.PackageName!)
            ?? throw new InvalidOperationException("The Android app launch activity is unavailable.");
        intent.SetAction(AndroidNotificationChannel.OpenAction);
        // Intent extras do not participate in PendingIntent equality; the per-rule data URI does.
        using var dataBuilder = new global::Android.Net.Uri.Builder();
        dataBuilder.Scheme("ccw-alert");
        dataBuilder.Authority(context.PackageName);
        dataBuilder.AppendPath(request.Id);
        using var data = dataBuilder.Build();
        intent.SetData(data);
        intent.AddFlags(ActivityFlags.ClearTop | ActivityFlags.SingleTop);
        intent.PutExtra(AndroidNotificationChannel.RouteKey, request.Route);
        using var pending = PendingIntent.GetActivity(context, 0, intent,
            PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable)
            ?? throw new InvalidOperationException("The Android alert launch intent could not be created.");
        using var style = new NotificationCompat.BigTextStyle();
        style.BigText(request.Body);
        using var builder = new NotificationCompat.Builder(context, AndroidNotificationChannel.Id);
        builder.SetSmallIcon(Resource.Drawable.ic_stat_alert);
        builder.SetContentTitle(request.Title);
        builder.SetContentText(request.Body);
        builder.SetStyle(style);
        builder.SetContentIntent(pending);
        builder.SetAutoCancel(true);
        if (!OperatingSystem.IsAndroidVersionAtLeast(26))
            builder.SetDefaults((int)NotificationDefaults.Sound);
        using var notification = builder.Build()
            ?? throw new InvalidOperationException("The Android alert could not be built.");
        using var manager = NotificationManagerCompat.From(context)
            ?? throw new InvalidOperationException("Android notifications are unavailable.");
        cancellationToken.ThrowIfCancellationRequested();
        manager.Notify(NotificationPlatformIds.From(request.Id), notification);
    }
}
