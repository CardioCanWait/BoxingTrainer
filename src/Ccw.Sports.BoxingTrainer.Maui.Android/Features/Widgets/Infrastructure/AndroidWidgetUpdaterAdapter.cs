using Android.Content;
using Ccw.Sports.BoxingTrainer.Ports.Contracts.Driving;

namespace Ccw.Sports.BoxingTrainer.Maui.Android.Features.Widgets.Infrastructure;

/// <summary>
/// Android implementation of <see cref="IWidgetUpdaterPort"/>: the widgets page calls it after saving the style so placed widgets redraw. A refresh
/// is requested by addressing <see cref="WidgetRefreshReceiver"/> directly, which keeps the work on the same path as the periodic alarm; that path also
/// re-arms the alarm with the saved interval, so a single request redraws and re-schedules.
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
}
