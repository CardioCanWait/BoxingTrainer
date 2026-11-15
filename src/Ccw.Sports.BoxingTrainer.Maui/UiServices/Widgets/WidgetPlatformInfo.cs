namespace Ccw.Sports.BoxingTrainer.Maui.UiServices.Widgets;

/// <summary>
/// Which widget platform the app runs on, decided once at startup (<see cref="MauiProgram"/>) so the widgets page's view model can tell Android from Apple
/// without reading device information itself. Android widgets support a background opacity and an auto-refresh interval; Apple widgets choose between
/// the system look and an opaque custom colour. Both false means a platform without home-screen widgets.
/// </summary>
public sealed record WidgetPlatformInfo(bool IsApple, bool IsAndroid);
