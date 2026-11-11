using Android.App;
using Android.Content;
using Ccw.Boxing.BoxingTrainer.Primitives.Features.Widgets;
using Microsoft.Maui.Storage;

namespace Ccw.Boxing.BoxingTrainer.Maui.Android.Features.Widgets.Infrastructure;

/// <summary>
/// Produces new widget data and schedules the periodic refresh. <see cref="Refresh"/> advances the sample widget's stored state and redraws the
/// placed widgets; <see cref="ScheduleAutoRefresh"/> arms an alarm that fires <see cref="WidgetRefreshReceiver"/> every refresh interval the user
/// saved. Where the sample counts refreshes, a real app would fetch its data here. Android alarm and broadcast mechanics stay in this class so
/// the application layer never touches them.
/// </summary>
internal static class WidgetRefreshManager
{
    private const double DefaultRefreshIntervalMinutes = 60;
    private const int AlarmRequestCode = 1001;

    /// <summary>The user's global widget refresh interval (the one setting shared by every widget), never shorter than five minutes.</summary>
    public static TimeSpan GetRefreshInterval() =>
        TimeSpan.FromMinutes(Math.Max(5, Preferences.Get(WidgetStyleSettings.RefreshIntervalKey, DefaultRefreshIntervalMinutes)));

    /// <summary>Advances the stored widget state to now and redraws the placed widgets.</summary>
    public static void Refresh(Context context)
    {
        SampleWidgetStore.Save(PureSampleWidgetSnapshot.Next(SampleWidgetStore.Load(), DateTimeOffset.UtcNow));
        WidgetUpdater.Update(context);
    }

    /// <summary>Arms (or re-arms) the repeating alarm that refreshes the widgets every <see cref="GetRefreshInterval"/>.</summary>
    public static void ScheduleAutoRefresh(Context context)
    {
        var pending = PendingIntent.GetBroadcast(
            context,
            AlarmRequestCode,
            new Intent(context, typeof(WidgetRefreshReceiver)),
            PendingIntentFlags.Immutable | PendingIntentFlags.UpdateCurrent);
        if (pending is null)
            return;

        var alarm = (AlarmManager?)context.GetSystemService(Context.AlarmService);
        var interval = (long)GetRefreshInterval().TotalMilliseconds;
        alarm?.SetRepeating(AlarmType.ElapsedRealtime, global::Android.OS.SystemClock.ElapsedRealtime() + interval, interval, pending);
    }
}
