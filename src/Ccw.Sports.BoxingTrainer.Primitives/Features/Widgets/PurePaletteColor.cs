namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Widgets;

/// <summary>
/// The colour maths of the widgets page's background palette, a rectangle where hue runs from left to right (a full turn) and brightness falls from the top (full)
/// to the bottom (black) at full saturation. The page's palette view turns a touch position into a colour with <see cref="FromPosition"/> and places its marker
/// with <see cref="ToPosition"/>; no drawing or UI types are involved, so the rules are unit-tested. Positions are fractions of the palette's width and height.
/// </summary>
public static class PurePaletteColor
{
    private const string DefaultBackground = "#1E1E1E";

    /// <summary>The <c>#RRGGBB</c> colour at a palette position; positions outside the palette (or not numbers) are clamped to its edges.</summary>
    public static string FromPosition(double x, double y)
    {
        var hue = Clamp01(x) * 6;
        if (hue >= 6)
            hue = 0;
        var sector = (int)hue;
        var fraction = hue - sector;
        var value = 1 - Clamp01(y);
        var falling = value * (1 - fraction);
        var rising = value * fraction;
        var (red, green, blue) = sector switch
        {
            0 => (value, rising, 0d),
            1 => (falling, value, 0d),
            2 => (0d, value, rising),
            3 => (0d, falling, value),
            4 => (rising, 0d, value),
            _ => (value, 0d, falling),
        };
        return $"#{Channel(red):X2}{Channel(green):X2}{Channel(blue):X2}";
    }

    /// <summary>The palette position of a <c>#RRGGBB</c> colour (its hue and brightness); the default background's position when the text is not a colour.</summary>
    public static (double X, double Y) ToPosition(string? hex)
    {
        var (red, green, blue) = Parse(hex) ?? Parse(DefaultBackground)!.Value;
        var max = Math.Max(red, Math.Max(green, blue));
        var delta = max - Math.Min(red, Math.Min(green, blue));
        double hue;
        if (delta == 0)
            hue = 0;
        else if (max == red)
            hue = (green - blue) / delta + (green < blue ? 6 : 0);
        else if (max == green)
            hue = (blue - red) / delta + 2;
        else
            hue = (red - green) / delta + 4;

        return (hue / 6, 1 - max);
    }

    private static (double Red, double Green, double Blue)? Parse(string? hex)
    {
        if (hex is not { Length: 7 } || hex[0] != '#' || !int.TryParse(hex.AsSpan(1), System.Globalization.NumberStyles.AllowHexSpecifier, System.Globalization.CultureInfo.InvariantCulture, out var rgb))
            return null;

        return (((rgb >> 16) & 255) / 255d, ((rgb >> 8) & 255) / 255d, (rgb & 255) / 255d);
    }

    private static double Clamp01(double value) => double.IsNaN(value) ? 0 : Math.Clamp(value, 0, 1);

    private static int Channel(double value) => (int)Math.Round(value * 255, MidpointRounding.AwayFromZero);
}
