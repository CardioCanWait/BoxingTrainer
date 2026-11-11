using Application = global::Android.App.Application;
using Android.App;
using Android.Content;
using Ccw.Foundation.Notifications;

namespace Ccw.Boxing.BoxingTrainer.Maui.Android.Features.Notifications;

/// <summary>
/// Maintains the existing Foundation alert channel identity while refreshing its localized labels.
/// Recreating the channel updates its text without resetting the user's notification settings.
/// </summary>
public static class AndroidNotificationChannel
{
    /// <summary>Persisted channel identity shared with the previous Shiny presenter.</summary>
    public const string Id = "ccw_alerts";

    /// <summary>Intent payload carrying the app's existing notification navigation route.</summary>
    public const string RouteKey = "ccw_route";

    /// <summary>Identifies notification opens without relying on a third-party intent filter.</summary>
    public const string OpenAction = "com.cardiocanwait.boxing.boxingtrainer.OPEN_ALERT";

    /// <summary>Updates the channel using texts resolved in the app's current language.</summary>
    public static void EnsureCreated(NotificationOptions options)
    {
        if (!OperatingSystem.IsAndroidVersionAtLeast(26))
            return;

        var texts = options.ChannelTextsProvider();
        using var manager = (NotificationManager)Application.Context.GetSystemService(Context.NotificationService)!;
        using var channel = new NotificationChannel(Id, texts.Name, NotificationImportance.Default)
        {
            Description = texts.Description
        };
        manager.CreateNotificationChannel(channel);
    }
}
