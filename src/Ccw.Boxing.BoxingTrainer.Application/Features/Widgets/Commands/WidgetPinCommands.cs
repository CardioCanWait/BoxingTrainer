namespace Ccw.Boxing.BoxingTrainer.Application.Features.Widgets.Commands;

/// <summary>Asks the system to pin one widget to the home screen; <paramref name="WidgetKind"/> is a <c>WidgetKinds</c> value. Handled by <c>WidgetPinService</c>.</summary>
public sealed record RequestWidgetPinCommand(string WidgetKind);
