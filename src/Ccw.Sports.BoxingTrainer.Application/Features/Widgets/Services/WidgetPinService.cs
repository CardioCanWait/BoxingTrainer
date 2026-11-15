using Ccw.Sports.BoxingTrainer.Application.Features.Widgets.Commands;
using Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Widgets;

namespace Ccw.Sports.BoxingTrainer.Application.Features.Widgets.Services;

/// <summary>
/// The widgets page's way of adding a widget: tells the screen whether the device can pin widgets from inside the app and, when the user taps
/// Add on a card, asks the platform (through <see cref="IWidgetPinPort"/>) to start the system's pin flow for that widget. A kind the app
/// does not declare in <see cref="WidgetKinds.All"/> is never forwarded to the platform, so a bad tag cannot reach it. The screen falls back
/// to its instructions dialog when this says no.
/// </summary>
public sealed class WidgetPinService(IWidgetPinPort pin)
{
    /// <summary>Whether the Add button should be offered on this device.</summary>
    public bool CanPin => pin.IsSupported;

    /// <summary>Asks the system to pin the widget; false when pinning is unsupported, the kind is unknown or the system declined.</summary>
    public async Task<bool> Handle(RequestWidgetPinCommand command, CancellationToken ct = default)
    {
        if (!pin.IsSupported || !WidgetKinds.All.Contains(command.WidgetKind))
            return false;

        return await pin.RequestPinAsync(command.WidgetKind, ct);
    }
}
