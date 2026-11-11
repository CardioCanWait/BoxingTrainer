using Android.Appwidget;
using Android.Content;

namespace Ccw.Boxing.BoxingTrainer.Maui.Android.Features.Widgets.Infrastructure;

/// <summary>
/// Redraws every placed widget from its stored state after a settings change or a refresh. Each provider stays responsible for its own data
/// and drawing; this single entry point keeps the app and the refresh receiver consistent. Add one block per provider when the app gets
/// more widgets (or iterate <see cref="AndroidWidgetCatalog.Entries"/>).
/// </summary>
internal static class WidgetUpdater
{
    /// <summary>Redraws all placed widgets and re-arms the periodic refresh with the saved interval.</summary>
    public static void Update(Context context)
    {
        var manager = AppWidgetManager.GetInstance(context);
        if (manager is null)
            return;

        var component = new ComponentName(context, Java.Lang.Class.FromType(typeof(SampleWidgetProvider)));
        foreach (var id in manager.GetAppWidgetIds(component) ?? [])
            SampleWidgetProvider.UpdateWidget(context, manager, id);

        WidgetRefreshManager.ScheduleAutoRefresh(context);
    }
}
