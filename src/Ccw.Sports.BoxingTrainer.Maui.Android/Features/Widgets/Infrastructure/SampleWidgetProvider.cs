using System.Globalization;
using Android.App;
using Android.Appwidget;
using Android.Content;
using Android.Widget;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Widgets;

namespace Ccw.Sports.BoxingTrainer.Maui.Android.Features.Widgets.Infrastructure;

/// <summary>
/// The starter's one Android widget: it shows how many times it refreshed and when, in the background colour and opacity the user chose on the
/// widgets page. Android instantiates it as the AppWidget provider (the attributes below generate the manifest receiver and point at
/// <c>sample_widget_info.xml</c>). Live data comes from <see cref="SampleWidgetStore"/>, which <see cref="WidgetRefreshManager"/> keeps current;
/// drawing is separated into <see cref="Build"/> so the live widget and the picker preview (<c>WidgetPreviewFactory</c>) share one drawing code
/// path. Replace the layout, the input and the store with an app's real widget content.
/// </summary>
[BroadcastReceiver(Enabled = true, Exported = true, Label = "@string/widget_provider_label")]
[IntentFilter(new[] { "android.appwidget.action.APPWIDGET_UPDATE" })]
[MetaData("android.appwidget.provider", Resource = "@xml/sample_widget_info")]
public sealed class SampleWidgetProvider : AppWidgetProvider
{
    private const int LaunchRequestCodeBase = 22000;

    /// <summary>Produces the first data as soon as the first widget is placed, so it never stays empty until the next scheduled refresh.</summary>
    public override void OnEnabled(Context? context)
    {
        base.OnEnabled(context);
        if (context is not null)
            WidgetRefreshManager.Refresh(context);
    }

    /// <summary>Redraws the widgets the launcher asks for and makes sure the periodic refresh is armed.</summary>
    public override void OnUpdate(Context? context, AppWidgetManager? appWidgetManager, int[]? appWidgetIds)
    {
        if (context is null || appWidgetManager is null || appWidgetIds is null)
            return;

        foreach (var widgetId in appWidgetIds)
            UpdateWidget(context, appWidgetManager, widgetId);

        WidgetRefreshManager.ScheduleAutoRefresh(context);
    }

    /// <summary>Draws one placed widget from the stored state and the saved style.</summary>
    internal static void UpdateWidget(Context context, AppWidgetManager manager, int widgetId)
    {
        var views = Build(context, widgetId, SampleWidgetInput.From(SampleWidgetStore.Load()));
        if (views is not null)
            manager.UpdateAppWidget(widgetId, views);
    }

    /// <summary>
    /// Draws the widget for <paramref name="input"/> without reading any stored data, so the live widget and the picker preview use this one
    /// drawing code. Returns null when the layout is missing from the app's resources.
    /// </summary>
    internal static RemoteViews? Build(Context context, int widgetId, SampleWidgetInput input)
    {
        var layoutId = WidgetAndroidResources.Layout(context, "sample_widget");
        if (layoutId <= 0)
            return null;

        var views = new RemoteViews(context.PackageName, layoutId);
        var rootId = WidgetAndroidResources.Id(context, "sample_widget_root");
        var titleId = WidgetAndroidResources.Id(context, "sample_widget_title");
        var valueId = WidgetAndroidResources.Id(context, "sample_widget_value");
        var labelId = WidgetAndroidResources.Id(context, "sample_widget_label");
        var timestampId = WidgetAndroidResources.Id(context, "sample_widget_timestamp");

        views.SetTextViewText(titleId, WidgetAndroidResources.GetString(context, "widget_provider_label"));
        views.SetTextViewText(valueId, input.RefreshCount?.ToString(CultureInfo.CurrentCulture) ?? "--");
        views.SetTextViewText(labelId, WidgetAndroidResources.GetString(context, "widget_sample_refreshes_label"));
        views.SetTextViewText(timestampId, input.RefreshedAt is { } refreshedAt
            ? TimeZoneInfo.ConvertTime(refreshedAt, input.TimeZone ?? TimeZoneInfo.Local).ToString("g", CultureInfo.CurrentCulture)
            : "--");

        views.SetInt(rootId, "setBackgroundColor", WidgetStyleSettings.GetBackgroundColor().ToArgb());
        views.SetTextColor(valueId, WidgetStyleSettings.GetPrimaryTextColor());
        views.SetTextColor(titleId, WidgetStyleSettings.GetSecondaryTextColor());
        views.SetTextColor(labelId, WidgetStyleSettings.GetSecondaryTextColor());
        views.SetTextColor(timestampId, WidgetStyleSettings.GetTertiaryTextColor());

        var launchIntent = string.IsNullOrWhiteSpace(context.PackageName)
            ? null
            : context.PackageManager?.GetLaunchIntentForPackage(context.PackageName);
        if (launchIntent is not null)
        {
            launchIntent.AddFlags(ActivityFlags.NewTask | ActivityFlags.SingleTop);
            launchIntent.PutExtra("ccw_widget", WidgetKinds.SampleWidget);
            var pendingIntent = PendingIntent.GetActivity(context, widgetId + LaunchRequestCodeBase, launchIntent, PendingIntentFlags.Immutable | PendingIntentFlags.UpdateCurrent);
            views.SetOnClickPendingIntent(rootId, pendingIntent);
        }

        return views;
    }
}

/// <summary>What the sample widget draws: how many refreshes happened (null before the first), when the last one was, and the time zone to show it in (the device's when null; previews pass UTC so their pictures do not depend on where they were drawn).</summary>
internal sealed record SampleWidgetInput(int? RefreshCount, DateTimeOffset? RefreshedAt, TimeZoneInfo? TimeZone = null)
{
    /// <summary>The input for a stored state; the empty input (shown as dashes) when there is none yet.</summary>
    public static SampleWidgetInput From(SampleWidgetSnapshot? snapshot)
        => snapshot is null
            ? new SampleWidgetInput(null, null)
            : new SampleWidgetInput(snapshot.RefreshCount, DateTimeOffset.FromUnixTimeSeconds(snapshot.ObservationUnixSeconds));
}
