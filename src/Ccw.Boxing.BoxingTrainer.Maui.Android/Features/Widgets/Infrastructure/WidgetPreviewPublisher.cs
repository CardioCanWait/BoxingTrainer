using System.Globalization;
using Android.Appwidget;
using Android.Content;
using Microsoft.Maui.Storage;

namespace Ccw.Boxing.BoxingTrainer.Maui.Android.Features.Widgets.Infrastructure;

/// <summary>
/// Removes previously published dynamic previews so launchers use the stable rendered preview images bundled with the app. Android 15 and newer
/// let an app publish generated previews that would replace the bundled image; the starter never publishes any, so this clears leftovers of older
/// builds once per installed build. Started from the Android composition root at app start, in the background.
/// </summary>
public static class WidgetPreviewPublisher
{
    private const string PublishedKey = "widget_static_preview_enabled";

    /// <summary>Clears dynamic previews on Android 15 and newer so the launcher uses the bundled images; does nothing on older versions.</summary>
    public static void PublishInBackground(Context context)
    {
        if (!OperatingSystem.IsAndroidVersionAtLeast(35))
            return;

        _ = Task.Run(() =>
        {
            try
            {
                if (OperatingSystem.IsAndroidVersionAtLeast(35))
                    Publish(context);
            }
            catch (Exception)
            {
                // A preview is a nicety of the picker; it must never take the app down or retry in a loop.
            }
        });
    }

    [System.Runtime.Versioning.SupportedOSPlatform("android35.0")]
    private static void Publish(Context context)
    {
        // The install time changes with every new build of the app, including debug builds that keep the same version number, so changed widgets republish.
        var installedAt = context.PackageManager?.GetPackageInfo(context.PackageName!, 0)?.LastUpdateTime ?? 0;
        var key = installedAt.ToString(CultureInfo.InvariantCulture);
        if (Preferences.Get(PublishedKey, string.Empty) == key)
            return;

        var manager = AppWidgetManager.GetInstance(context);
        if (manager is null)
            return;

        foreach (var entry in AndroidWidgetCatalog.Entries)
        {
            var provider = new ComponentName(context, Java.Lang.Class.FromType(entry.Provider));
            manager.RemoveWidgetPreview(provider, AppWidgetCategory.HomeScreen);
        }

        Preferences.Set(PublishedKey, key);
    }
}
