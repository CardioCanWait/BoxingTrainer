using System.Globalization;
using Ccw.Sports.BoxingTrainer.Domain.Features.AppUpdate;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.AppUpdate;

/// <summary>
/// Turns the text of a version into an <see cref="AppVersion"/>. It accepts <c>MAJOR.MINOR.PATCH</c> of plain non-negative numbers, with an optional leading
/// <c>v</c> (the pipeline names releases <c>v1.30.18116</c>); anything else (two parts, four parts, a pre-release suffix, a blank) is not a version, so the update check treats it
/// as "unknown" and shows nothing instead of guessing. Used for the installed version and for the versions read from the release notes service.
/// </summary>
public static class PureAppVersion
{
    /// <summary>Returns true and the version when <paramref name="text"/> is a valid version; false otherwise.</summary>
    public static bool TryParse(string? text, out AppVersion version)
    {
        version = default;
        if (string.IsNullOrWhiteSpace(text))
            return false;

        var span = text.Trim().AsSpan();
        if (span[0] is 'v' or 'V')
            span = span[1..];

        var parts = span.ToString().Split('.');
        if (parts.Length != 3
            || !TryPart(parts[0], out var major)
            || !TryPart(parts[1], out var minor)
            || !TryPart(parts[2], out var patch))
            return false;

        version = new AppVersion(major, minor, patch);
        return true;
    }

    private static bool TryPart(string part, out int value)
    {
        value = 0;
        // Digits only: int.TryParse alone would accept a sign, spaces or other culture-specific forms.
        return part.Length is > 0 and <= 9
            && part.All(char.IsAsciiDigit)
            && int.TryParse(part, NumberStyles.None, CultureInfo.InvariantCulture, out value);
    }
}
