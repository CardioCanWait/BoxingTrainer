using System.Globalization;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Diagnostics;

/// <summary>
/// Writes and reads timestamps in a culture-independent form (ISO 8601, UTC).
/// Storing display strings in the culture active when written causes parsing errors
/// when the user subsequently changes the application language.
/// </summary>
public static class PureStoredTimestamp
{
    /// <summary>
    /// Formats a UTC source time for storage. A <see cref="DateTimeKind.Unspecified"/> value is taken as UTC,
    /// the same reading <see cref="DateTime.ToLocalTime"/> gives it, so the stored and the displayed time never disagree.
    /// </summary>
    public static string Format(DateTime timestamp)
    {
        var utc = timestamp.Kind == DateTimeKind.Local
            ? timestamp.ToUniversalTime()
            : DateTime.SpecifyKind(timestamp, DateTimeKind.Utc);
        return utc.ToString("O", CultureInfo.InvariantCulture);
    }

    /// <summary>Reads a value written by <see cref="Format"/>; false for an empty or unreadable value.</summary>
    public static bool TryParse(string? raw, out DateTime utcTimestamp)
    {
        utcTimestamp = default;
        if (!DateTimeOffset.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var parsed))
            return false;

        utcTimestamp = parsed.UtcDateTime;
        return true;
    }
}
