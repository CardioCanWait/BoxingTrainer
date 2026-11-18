using Ccw.Sports.BoxingTrainer.Domain.Audio;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;

/// <summary>
/// Converts the stored voice cue style text to and from <see cref="TechniqueCueStyle"/>. Anything that is not exactly a
/// known stored value (missing, empty, unknown, different case or a value written by a newer app version) means the
/// default <see cref="TechniqueCueStyle.Names"/>, so a damaged or foreign setting never silences or confuses the coach.
/// </summary>
public static class PureVoiceCueSettings
{
    /// <summary>Stored text of <see cref="TechniqueCueStyle.Names"/>.</summary>
    public const string NamesValue = "names";

    /// <summary>Stored text of <see cref="TechniqueCueStyle.Numbers"/>.</summary>
    public const string NumbersValue = "numbers";

    /// <summary>The style for a stored value; <see cref="TechniqueCueStyle.Names"/> for anything unrecognized.</summary>
    public static TechniqueCueStyle ParseStyle(string? stored) =>
        string.Equals(stored, NumbersValue, StringComparison.Ordinal) ? TechniqueCueStyle.Numbers : TechniqueCueStyle.Names;

    /// <summary>The text to store for <paramref name="style"/>.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The style is not a defined value.</exception>
    public static string ToStoredValue(TechniqueCueStyle style) => style switch
    {
        TechniqueCueStyle.Names => NamesValue,
        TechniqueCueStyle.Numbers => NumbersValue,
        _ => throw new ArgumentOutOfRangeException(nameof(style), style, "Unknown technique cue style."),
    };
}
