using System.Globalization;
using Android.App;
using Android.Content;
using Android.Content.Res;
using Android.Graphics;
using Android.Views;
using Android.Widget;
using Ccw.Boxing.BoxingTrainer.Primitives.Features.Widgets;
using Microsoft.Maui.Storage;

namespace Ccw.Boxing.BoxingTrainer.Maui.Android.Features.Widgets.Infrastructure;

/// <summary>
/// Developer tool that writes one PNG per widget, drawn by <see cref="WidgetPreviewFactory"/>, into the app's external files folder
/// (<c>widget-previews/&lt;drawable name&gt;.png</c>, named like the drawables) when it receives <see cref="ActionExport"/>. The PNGs are the static
/// preview images that launchers show in the widget picker and that the in-app widgets page shows; they are committed to the repository and refreshed
/// by <c>scripts/regenerate-widget-previews.sh</c> after a widget's look changed. The receiver is not exported, so no other app can trigger it, and it
/// only ever writes into the app's own folder; the script starts it with <c>adb shell run-as &lt;package&gt; am broadcast -a ccw.widget.EXPORT_PREVIEWS -p &lt;package&gt;</c>.
/// </summary>
[BroadcastReceiver(Enabled = true, Exported = false)]
[IntentFilter(new[] { ActionExport })]
public sealed class WidgetPreviewExportReceiver : BroadcastReceiver
{
    /// <summary>The broadcast action that starts the export.</summary>
    public const string ActionExport = "ccw.widget.EXPORT_PREVIEWS";

    private const string FolderName = "widget-previews";

    /// <summary>Draws every previewable widget in English with the default style and writes the PNG files.</summary>
    public override void OnReceive(Context? context, Intent? intent)
    {
        if (context is null || intent?.Action != ActionExport)
            return;

        var folder = System.IO.Path.Combine(context.GetExternalFilesDir(null)?.AbsolutePath ?? context.FilesDir!.AbsolutePath, FolderName);
        Directory.CreateDirectory(folder);
        // A fixed moment, so regenerating from unchanged sources gives the same pictures instead of embedding the time of the run.
        var now = PureWidgetPreviewSample.PreviewMoment;
        var density = context.Resources?.DisplayMetrics?.Density ?? 1f;

        // The committed images must not depend on whose phone drew them, so they are drawn in English and with the default widget style.
        using var defaults = new DefaultLook();
        var english = EnglishContext(context);
        foreach (var entry in WidgetPreviewFactory.Entries)
        {
            var views = entry.Build(english, now);
            if (views is null)
                continue;

            using var bitmap = Render(english, views, entry.Size, density);
            using var stream = File.Create(System.IO.Path.Combine(folder, entry.DrawableName + ".png"));
            bitmap.Compress(Bitmap.CompressFormat.Png!, 100, stream);
        }
    }

    /// <summary>A context whose resources are English whatever language the phone uses, so layouts and strings of the previews are always English.</summary>
    private static Context EnglishContext(Context context)
    {
        var configuration = new Configuration(context.Resources?.Configuration);
        configuration.SetLocale(Java.Util.Locale.English!);
        return context.CreateConfigurationContext(configuration) ?? context;
    }

    /// <summary>
    /// Puts the user's widget style back to the defaults and the culture to English while it exists, and restores what was stored when it is disposed,
    /// so exporting on a phone with a custom background does not leak it into the images, or change the user's settings.
    /// </summary>
    private sealed class DefaultLook : IDisposable
    {
        private readonly CultureInfo _culture = CultureInfo.CurrentCulture;
        private readonly bool _hadBackground = Preferences.ContainsKey(WidgetStyleSettings.BackgroundKey);
        private readonly string _background = Preferences.Get(WidgetStyleSettings.BackgroundKey, string.Empty);
        private readonly bool _hadOpacity = Preferences.ContainsKey(WidgetStyleSettings.OpacityKey);
        private readonly double _opacity = Preferences.Get(WidgetStyleSettings.OpacityKey, 0d);

        public DefaultLook()
        {
            Preferences.Remove(WidgetStyleSettings.BackgroundKey);
            Preferences.Remove(WidgetStyleSettings.OpacityKey);
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
        }

        public void Dispose()
        {
            CultureInfo.CurrentCulture = _culture;
            if (_hadBackground)
                Preferences.Set(WidgetStyleSettings.BackgroundKey, _background);
            if (_hadOpacity)
                Preferences.Set(WidgetStyleSettings.OpacityKey, _opacity);
        }
    }

    /// <summary>Inflates the views the way a launcher would and draws them at the widget's size.</summary>
    private static Bitmap Render(Context context, RemoteViews views, WidgetSizeDp size, float density)
    {
        var width = (int)(size.WidthDp * density);
        var height = (int)(size.HeightDp * density);
        var view = views.Apply(context, new FrameLayout(context))!;
        view.Measure(global::Android.Views.View.MeasureSpec.MakeMeasureSpec(width, MeasureSpecMode.Exactly), global::Android.Views.View.MeasureSpec.MakeMeasureSpec(height, MeasureSpecMode.Exactly));
        view.Layout(0, 0, width, height);
        var bitmap = Bitmap.CreateBitmap(width, height, Bitmap.Config.Argb8888!)!;
        view.Draw(new Canvas(bitmap));
        return bitmap;
    }
}
