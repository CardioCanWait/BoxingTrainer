using System.Globalization;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Customization;

/// <summary>
/// Deterministic parsing of the values a user types into the customize screen's tap-to-edit dialog: a whole number of rounds, or a duration written as
/// <c>m:ss</c> (for example <c>2:30</c>) or as plain seconds (for example <c>150</c>). Parsing only recognises the text; clamping and snapping onto the slider grid is done afterwards
/// by <see cref="PureCustomWorkoutRequest.Snap"/>, so typed and dragged values land on the same steps.
/// </summary>
public static class PureCustomValueInput
{
    private const int MaxDigits = 5;

    /// <summary>Parses a whole, non-negative number; returns <see langword="null"/> when the text is not one.</summary>
    public static int? ParseWholeNumber(string? text)
    {
        var trimmed = text?.Trim();
        return IsDigits(trimmed) ? int.Parse(trimmed!, CultureInfo.InvariantCulture) : null;
    }

    /// <summary>Parses <c>m:ss</c> (seconds 0 to 59) or plain seconds into a number of seconds; returns <see langword="null"/> when the text is neither.</summary>
    public static int? ParseDurationSeconds(string? text)
    {
        var trimmed = text?.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            return null;
        }

        var parts = trimmed.Split(':');
        return parts.Length switch
        {
            1 => ParseWholeNumber(parts[0]),
            2 when IsDigits(parts[0].Trim()) && IsDigits(parts[1].Trim()) && int.Parse(parts[1].Trim(), CultureInfo.InvariantCulture) < 60
                => (int.Parse(parts[0].Trim(), CultureInfo.InvariantCulture) * 60) + int.Parse(parts[1].Trim(), CultureInfo.InvariantCulture),
            _ => null,
        };
    }

    private static bool IsDigits(string? text) =>
        !string.IsNullOrEmpty(text) && text.Length <= MaxDigits && text.All(static c => c is >= '0' and <= '9');
}
