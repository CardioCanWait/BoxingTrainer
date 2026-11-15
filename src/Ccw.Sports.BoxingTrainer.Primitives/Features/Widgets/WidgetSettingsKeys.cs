namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Widgets;

/// <summary>
/// The app-settings keys under which the widgets page stores the user's widget choices. The iOS settings writer reads them to build the shared settings
/// document, and the Android widget reads the colour, opacity and interval from its preferences under the same names (its <c>WidgetStyleSettings</c>
/// keeps matching literals because the Android project has no access to the settings abstraction).
/// </summary>
public static class WidgetSettingsKeys
{
    /// <summary>The background colour as <c>#RRGGBB</c>.</summary>
    public const string BackgroundColor = "widget_bg_color";

    /// <summary>The background opacity from 0 to 1 (Android only).</summary>
    public const string BackgroundOpacity = "widget_bg_opacity";

    /// <summary>The refresh interval in minutes.</summary>
    public const string RefreshIntervalMinutes = "widget_refresh_interval_minutes";

    /// <summary>The Apple look: <c>custom</c> or <c>system</c>.</summary>
    public const string AppleAppearance = "widget_apple_appearance";
}
