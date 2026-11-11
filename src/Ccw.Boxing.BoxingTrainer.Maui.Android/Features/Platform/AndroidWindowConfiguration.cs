using AndroidX.Core.View;
using Microsoft.Maui.Hosting;
using Microsoft.Maui.LifecycleEvents;

namespace Ccw.Boxing.BoxingTrainer.Maui.Android.Features.Platform;

/// <summary>
/// Applies AndroidX's compatibility edge-to-edge window setup when MAUI activities are created.
/// Android composition registers this bootstrap so native window APIs stay outside the shared head;
/// the pages retain responsibility for protecting their content with MAUI safe-area insets.
/// </summary>
public static class AndroidWindowConfiguration
{
    /// <summary>Registers native window setup for each Android activity created by the MAUI application.</summary>
    public static void Configure(MauiAppBuilder builder)
    {
        builder.ConfigureLifecycleEvents(events => events.AddAndroid(android =>
            android.OnCreate(static (activity, _) =>
            {
                if (activity.Window is { } window)
                    WindowCompat.EnableEdgeToEdge(window);
            })));
    }
}
