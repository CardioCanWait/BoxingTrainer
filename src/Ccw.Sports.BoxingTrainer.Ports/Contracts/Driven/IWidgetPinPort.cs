namespace Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;

/// <summary>
/// External boundary to the operating system's "pin a widget to the home screen" request (Android AppWidgetManager.RequestPinAppWidget). Exists so the
/// widgets page can offer an Add button for a widget without the user leaving the app to open the launcher's picker; the system then shows its own
/// confirmation, which is the same step the picker ends with. Only some platforms and launchers can do this: iOS has no such API and some Android
/// launchers refuse, so <see cref="IsSupported"/> tells the UI whether to offer the button at all. The widget pin service depends on it and a platform adapter implements it.
/// </summary>
public interface IWidgetPinPort
{
    /// <summary>Whether this device can pin widgets from inside the app; false on platforms or launchers without the capability.</summary>
    bool IsSupported { get; }

    /// <summary>Asks the system to pin the widget of <paramref name="widgetKind"/> (a <c>WidgetKinds</c> value); true only when the widget was really added to the home screen (the platform's success callback arrived); false when it declined, quietly dropped the request or the user did not confirm in time.</summary>
    Task<bool> RequestPinAsync(string widgetKind, CancellationToken cancellationToken = default);
}
