using Android.Graphics;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Widgets;
using Microsoft.Maui.Storage;
using AColor = Android.Graphics.Color;

namespace Ccw.Sports.BoxingTrainer.Maui.Android.Features.Widgets.Infrastructure;

/// <summary>
/// The widget style the user chose on the widgets page, read from the app preferences when a widget is drawn. The page writes the
/// background colour and opacity under the keys below; this class turns them into an Android colour with alpha and picks text colours that
/// stay readable on the chosen background (via <see cref="PureWidgetAppearanceSettings.LegibleForeground"/>). Without saved values the
/// widget uses the dark default.
/// </summary>
internal static class WidgetStyleSettings
{
    /// <summary>Preference key of the background colour (<c>#RRGGBB</c>).</summary>
    internal const string BackgroundKey = "widget_bg_color";

    /// <summary>Preference key of the background opacity (0 to 1).</summary>
    internal const string OpacityKey = "widget_bg_opacity";

    /// <summary>Preference key of the refresh interval in minutes, shared by every widget.</summary>
    internal const string RefreshIntervalKey = "widget_refresh_interval_minutes";

    private const string DefaultBackground = "#1E1E1E";
    private const double DefaultOpacity = 1d;

    /// <summary>The saved background colour including the saved opacity as alpha.</summary>
    public static AColor GetBackgroundColor()
    {
        var opacity = Math.Clamp(Preferences.Get(OpacityKey, DefaultOpacity), 0d, 1d);
        var baseColor = ParseColor(Preferences.Get(BackgroundKey, DefaultBackground), DefaultBackground);
        return AColor.Argb((int)(opacity * 255), baseColor.R, baseColor.G, baseColor.B);
    }

    /// <summary>The text colour for headline content, adjusted until it is readable on the saved background.</summary>
    public static AColor GetPrimaryTextColor() => Readable("#FFFFFF");

    /// <summary>The text colour for labels, adjusted until it is readable on the saved background.</summary>
    public static AColor GetSecondaryTextColor() => Readable("#BBBBBB");

    /// <summary>The text colour for the least important text, adjusted until it is readable on the saved background.</summary>
    public static AColor GetTertiaryTextColor() => Readable("#777777");

    private static AColor Readable(string preferred)
    {
        var background = Preferences.Get(BackgroundKey, DefaultBackground);
        return ParseColor(PureWidgetAppearanceSettings.LegibleForeground(background, preferred), preferred);
    }

    private static AColor ParseColor(string? hex, string fallback)
    {
        try
        {
            return AColor.ParseColor(string.IsNullOrWhiteSpace(hex) ? fallback : hex);
        }
        catch (Java.Lang.IllegalArgumentException)
        {
            return AColor.ParseColor(fallback);
        }
    }
}
