using Android.App;
using Android.Appwidget;
using Android.Content;
using Android.OS;
using Android.Widget;
using Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;

namespace Ccw.Sports.BoxingTrainer.Maui.Android.Features.Widgets.Infrastructure;

/// <summary>
/// Android implementation of <see cref="IWidgetPinPort"/>: asks the launcher, through AppWidgetManager.RequestPinAppWidget (Android 8 and newer), to
/// offer pinning one of the app's widgets, which opens the system's own confirmation. Exists so the in-app widgets page can add a widget in one
/// tap. The provider of each kind comes from <see cref="AndroidWidgetCatalog"/>. The request alone proves nothing: the API reports success even when
/// the launcher or the vendor's permission layer (MIUI's "home screen shortcuts" permission) quietly drops it. So the request carries a success
/// callback (<see cref="WidgetPinResultReceiver"/>, matched by a per-request token) and the answer is true only when the launcher reports the widget as added; when that does not
/// happen within <see cref="ConfirmationTimeout"/> the answer is false and the page falls back to written instructions. On success a toast says the
/// widget was added, because some launchers place it without any dialog. Launchers that cannot pin report it through <see cref="IsSupported"/>.
/// </summary>
public sealed class AndroidWidgetPinAdapter : IWidgetPinPort
{
    /// <summary>How long the user gets to confirm the launcher's own dialog (if it shows one) before the request counts as not done.</summary>
    internal static readonly TimeSpan ConfirmationTimeout = TimeSpan.FromSeconds(30);

    private static int _requestCode;

    /// <inheritdoc />
    public bool IsSupported
    {
        get
        {
            if (!OperatingSystem.IsAndroidVersionAtLeast(26))
                return false;

            var manager = AppWidgetManager.GetInstance(global::Android.App.Application.Context);
            return manager is not null && manager.IsRequestPinAppWidgetSupported;
        }
    }

    /// <inheritdoc />
    public async Task<bool> RequestPinAsync(string widgetKind, CancellationToken cancellationToken = default)
    {
        if (!OperatingSystem.IsAndroidVersionAtLeast(26))
            return false;

        var provider = AndroidWidgetCatalog.Entries.FirstOrDefault(entry => entry.Kind == widgetKind)?.Provider;
        var context = global::Android.App.Application.Context;
        var manager = AppWidgetManager.GetInstance(context);
        if (provider is null || manager is null || !manager.IsRequestPinAppWidgetSupported)
            return false;

        // Each request has its own token and its own PendingIntent (distinct request code), so its callback confirms only itself.
        var (token, added) = WidgetPinResultReceiver.Requests.Begin();
        var callback = PendingIntent.GetBroadcast(
            context,
            Interlocked.Increment(ref _requestCode),
            new Intent(context, typeof(WidgetPinResultReceiver)).SetAction(WidgetPinResultReceiver.ActionPinned).PutExtra(WidgetPinResultReceiver.ExtraToken, token),
            PendingIntentFlags.Immutable | PendingIntentFlags.UpdateCurrent);
        var component = new ComponentName(context, Java.Lang.Class.FromType(provider));
        try
        {
            if (!manager.RequestPinAppWidget(component, null, callback))
                return false;

            var finished = await Task.WhenAny(added, Task.Delay(ConfirmationTimeout, cancellationToken));
            var success = finished == added && added.Result;
            if (success)
                ShowAddedToast(context);
            return success;
        }
        finally
        {
            WidgetPinResultReceiver.Requests.Forget(token);
        }
    }

    /// <summary>Tells the user the widget was added: some launchers place it straight away without any dialog, so nothing on screen would say that anything happened.</summary>
    private static void ShowAddedToast(Context context)
    {
        var text = WidgetAndroidResources.GetString(context, "widget_added_toast");
        new Handler(Looper.MainLooper!).Post(() => Toast.MakeText(context, text, ToastLength.Long)?.Show());
    }
}
