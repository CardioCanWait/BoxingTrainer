namespace Ccw.Sports.BoxingTrainer.Application.Features.Widgets.Commands;

/// <summary>
/// The widget appearance the user chose on the widgets page: background colour as <c>#RRGGBB</c>, background opacity (0 to 1, Android only), refresh interval in
/// minutes and the Apple look (<c>custom</c> or <c>system</c>). The values are bounded by <c>WidgetAppearanceService</c> before anything is stored.
/// </summary>
public sealed record SaveWidgetAppearanceCommand(string BackgroundColorHex, double Opacity, double RefreshIntervalMinutes, string AppleAppearance);
