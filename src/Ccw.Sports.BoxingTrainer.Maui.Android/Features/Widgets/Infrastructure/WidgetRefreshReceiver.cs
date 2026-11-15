using Android.App;
using Android.Content;

namespace Ccw.Sports.BoxingTrainer.Maui.Android.Features.Widgets.Infrastructure;

/// <summary>
/// Receives the periodic refresh alarm armed by <see cref="WidgetRefreshManager.ScheduleAutoRefresh"/> and the app's explicit refresh request
/// (<c>AndroidWidgetUpdaterAdapter</c>), then refreshes the widgets. The receiver is not exported and is always addressed by class, so no other app
/// can trigger it and no action string has to be unique per app. It keeps the broadcast alive with <c>GoAsync</c> until the work finished.
/// </summary>
[BroadcastReceiver(Enabled = true, Exported = false)]
public sealed class WidgetRefreshReceiver : BroadcastReceiver
{
    /// <summary>Refreshes the widgets off the main thread and releases the broadcast afterwards.</summary>
    public override void OnReceive(Context? context, Intent? intent)
    {
        if (context is null)
            return;

        var pending = GoAsync();
        _ = Task.Run(() =>
        {
            try
            {
                WidgetRefreshManager.Refresh(context);
            }
            finally
            {
                pending?.Finish();
            }
        });
    }
}
