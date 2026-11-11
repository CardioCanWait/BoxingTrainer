using System.Text.Json;

namespace Ccw.Boxing.BoxingTrainer.Primitives.Features.Widgets;

/// <summary>
/// Deterministic rules for the widget appearance preferences: bounds them into the contract the native widgets accept, normalizes the
/// Apple appearance choice, protects against documents from a newer app version, and keeps a foreground colour readable on the chosen
/// background. Used by the widgets page view model before it saves, by the iOS settings writer when it serializes, and by the Android
/// widget when it picks its text colour; no I/O, so every rule is unit-testable.
/// </summary>
public static class PureWidgetAppearanceSettings
{
    private const string DefaultBackground = "#1E1E1E";

    /// <summary>Falls back to the opaque custom style for unrecognized Apple preferences.</summary>
    public static string NormalizeAppleAppearance(string? appearance)
        => appearance == "system" ? "system" : "custom";

    /// <summary>Keeps the preferred colour when it is readable on <paramref name="background"/> (contrast 4.5), otherwise moves it toward black or white until it is.</summary>
    public static string LegibleForeground(string background, string preferred)
    {
        background = IsRgbHex(background) ? background : DefaultBackground;
        preferred = IsRgbHex(preferred) ? preferred : "#FFFFFF";
        var backgroundLuminance = Luminance(background);
        var target = backgroundLuminance > .179 ? 0 : 255;
        for (var step = 0; step <= 10; step++)
        {
            int Channel(int offset)
                => (int)Math.Round(Convert.ToInt32(preferred.Substring(offset, 2), 16) * (1 - step / 10d) + target * step / 10d, MidpointRounding.AwayFromZero);
            var candidate = $"#{Channel(1):X2}{Channel(3):X2}{Channel(5):X2}";
            var luminance = Luminance(candidate);
            if ((Math.Max(luminance, backgroundLuminance) + .05) / (Math.Min(luminance, backgroundLuminance) + .05) >= 4.5)
                return candidate;
        }

        return target == 0 ? "#000000" : "#FFFFFF";
    }

    /// <summary>True when the JSON document declares a <c>settingsVersion</c> above 1, so an older reader must not interpret its fields.</summary>
    public static bool IsFutureVersion(ReadOnlyMemory<byte> bytes)
    {
        try
        {
            using var document = JsonDocument.Parse(bytes);
            return document.RootElement.ValueKind == JsonValueKind.Object
                && document.RootElement.TryGetProperty("settingsVersion", out var version)
                && version.ValueKind == JsonValueKind.Number
                && version.TryGetDouble(out var number) && number > 1;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    /// <summary>Builds the bounded contract: invalid colours become the default, opacity is clamped to 0..1, the interval to 5..10080 minutes.</summary>
    public static WidgetAppearanceSettings Create(string? background, double opacity, double refreshIntervalMinutes, string? appleAppearance = null)
    {
        var normalizedInterval = double.IsFinite(refreshIntervalMinutes)
            ? (int)Math.Round(Math.Clamp(refreshIntervalMinutes, 5, 10080), MidpointRounding.AwayFromZero)
            : 60;
        return new(1, IsRgbHex(background) ? background! : DefaultBackground,
            double.IsFinite(opacity) ? Math.Clamp(opacity, 0, 1) : 1, normalizedInterval, NormalizeAppleAppearance(appleAppearance));
    }

    private static bool IsRgbHex(string? color)
        => color is { Length: 7 } && color[0] == '#'
            && color.AsSpan(1).ContainsAnyExcept("0123456789abcdefABCDEF") == false;

    private static double Luminance(string hex)
    {
        static double Linear(int value)
        {
            var component = value / 255d;
            return component <= .04045 ? component / 12.92 : Math.Pow((component + .055) / 1.055, 2.4);
        }

        return .2126 * Linear(Convert.ToInt32(hex.Substring(1, 2), 16))
            + .7152 * Linear(Convert.ToInt32(hex.Substring(3, 2), 16))
            + .0722 * Linear(Convert.ToInt32(hex.Substring(5, 2), 16));
    }
}
