using Android.Content;
using Ccw.Foundation.Notifications;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Maui;
using Microsoft.Maui.Hosting;
using Microsoft.Maui.LifecycleEvents;

namespace Ccw.Sports.BoxingTrainer.Maui.Android.Features.Notifications;

/// <summary>
/// Connects native alert taps and channel refresh to the Android activity lifecycle. Both cold and
/// warm opens publish through Foundation's existing dispatcher, which buffers routes until navigation
/// is ready. Consuming the action prevents activity recreation from recording the same tap again.
/// </summary>
public static class AndroidNotificationLifecycle
{
    /// <summary>Registers lifecycle hooks only when selected by the Huawei composition root.</summary>
    public static void Configure(MauiAppBuilder builder)
    {
        builder.ConfigureLifecycleEvents(events => events.AddAndroid(android => android
            .OnCreate(static (activity, state) =>
            {
                if (state is null)
                    Publish(activity.Intent);
            })
            .OnNewIntent(static (_, intent) => Publish(intent))
            .OnResume(static _ =>
            {
                var options = IPlatformApplication.Current?.Services?.GetService<NotificationOptions>();
                if (options is not null)
                    AndroidNotificationChannel.EnsureCreated(options);
            })));
    }

    private static void Publish(Intent? intent)
    {
        if (intent?.Action != AndroidNotificationChannel.OpenAction)
            return;
        var dispatcher = IPlatformApplication.Current?.Services?.GetService<NotificationActivationDispatcher>();
        if (dispatcher is null)
            return;
        var route = intent.GetStringExtra(AndroidNotificationChannel.RouteKey);
        intent.RemoveExtra(AndroidNotificationChannel.RouteKey);
        intent.SetAction(null);
        dispatcher.Publish(route);
    }
}
