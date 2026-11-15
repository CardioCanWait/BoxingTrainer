using Android.Content;
using Ccw.Sports.BoxingTrainer.Ports.Contracts.Driving;

namespace Ccw.Sports.BoxingTrainer.Maui.Android.Features.Widgets.Infrastructure;

/// <summary>
/// Android implementation of <see cref="IWidgetUpdaterPort"/>: the widgets page calls it after saving the style so placed widgets redraw. A refresh
/// is requested by addressing <see cref="WidgetRefreshReceiver"/> directly, which keeps the work on the same path as the periodic alarm; scheduling
/// re-arms that alarm with the saved interval.
/// </summary>
public sealed class AndroidWidgetUpdaterAdapter : IWidgetUpdaterPort
{
    /// <inheritdoc />
    public Task RefreshWidgetsAsync()
    {
        var context = global::Android.App.Application.Context;
        context.SendBroadcast(new Intent(context, typeof(WidgetRefreshReceiver)));
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task ScheduleAutoRefreshAsync()
    {
        WidgetRefreshManager.ScheduleAutoRefresh(global::Android.App.Application.Context);
        return Task.CompletedTask;
    }
}
