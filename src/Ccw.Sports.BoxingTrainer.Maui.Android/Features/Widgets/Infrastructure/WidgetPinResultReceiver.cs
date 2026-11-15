using Android.App;
using Android.Content;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Widgets;

namespace Ccw.Sports.BoxingTrainer.Maui.Android.Features.Widgets.Infrastructure;

/// <summary>
/// Receives the success callback the launcher fires when a widget requested through AppWidgetManager.RequestPinAppWidget was really added to the home
/// screen. <see cref="AndroidWidgetPinAdapter"/> waits for it, because the request call itself reports success even when the launcher or a vendor
/// permission layer silently drops the request. Every request carries its own token in the callback intent and <see cref="PendingPinRequests"/> matches the
/// token, so a late callback of an earlier request can never confirm a later one. The receiver is not exported and is always addressed by class; only the
/// intent the app handed to the launcher can reach it.
/// </summary>
[BroadcastReceiver(Enabled = true, Exported = false)]
public sealed class WidgetPinResultReceiver : BroadcastReceiver
{
    /// <summary>The action of the callback intent.</summary>
    public const string ActionPinned = "ccw.widget.PINNED";

    /// <summary>The intent extra that carries the request token.</summary>
    public const string ExtraToken = "ccw.widget.PIN_TOKEN";

    /// <summary>The pin requests that still wait for their callback.</summary>
    internal static PendingPinRequests Requests { get; } = new();

    /// <summary>Completes the request the callback's token belongs to as successful.</summary>
    public override void OnReceive(Context? context, Intent? intent)
    {
        if (intent?.Action == ActionPinned)
            Requests.Complete(intent.GetStringExtra(ExtraToken));
    }
}
