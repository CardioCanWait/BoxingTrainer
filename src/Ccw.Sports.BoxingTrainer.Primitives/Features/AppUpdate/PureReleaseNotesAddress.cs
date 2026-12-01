namespace Ccw.Sports.BoxingTrainer.Primitives.Features.AppUpdate;

/// <summary>
/// The rules for where this app's release notes live, from the site address and app name that arrive through remote configuration: the site is empty (feature off) or an absolute https
/// address without credentials, query or fragment , and the app name is the kebab-case folder name of the shared release notes service. The
/// composition root attaches <see cref="Problem"/> to the settings validation, so a wrong remote value falls back to the defaults as a whole, and builds the client's base address with
/// <see cref="BaseAddress"/>.
/// </summary>
public static class PureReleaseNotesAddress
{
    private const int MaxAppIdLength = 64;

    /// <summary>Returns null if the site address and app name are acceptable, otherwise a short explanation of what is wrong.</summary>
    public static string? Problem(string? baseUrl, string? appId)
    {
        if (SiteProblem(baseUrl) is { } problem)
            return $"BaseUrl {problem}";

        return IsAppId(appId) ? null : "AppId must be a kebab-case name (lowercase letters, digits, single hyphens)";
    }

    /// <summary>
    /// Turns the app key of the app's identity (for example <c>WorkoutTracker</c>) into the kebab-case folder name of the release notes service (<c>workout-tracker</c>): word boundaries (lower-to-upper case changes and the end of an acronym such as the API in <c>MyAPIClient</c>)
    /// become hyphens, everything is lowercased and characters other than letters and digits are dropped. Returns an empty string when nothing is left.
    /// </summary>
    public static string AppIdFromAppKey(string? appKey)
    {
        if (string.IsNullOrWhiteSpace(appKey))
            return string.Empty;

        var result = new System.Text.StringBuilder();
        var previous = '\0';
        for (var i = 0; i < appKey.Length; i++)
        {
            var c = appKey[i];
            if (!char.IsAsciiLetterOrDigit(c))
            {
                previous = '\0';
                continue;
            }

            // A word starts at an upper-case letter that follows a lower-case letter or digit (WorkoutTracker), or that ends a run of capitals and begins a lower-case word (MyAPIClient -> my-api-client).
            var nextIsLower = i + 1 < appKey.Length && char.IsAsciiLetterLower(appKey[i + 1]);
            var startsWord = char.IsAsciiLetterUpper(c)
                && (char.IsAsciiLetterLower(previous) || char.IsAsciiDigit(previous) || (char.IsAsciiLetterUpper(previous) && nextIsLower));
            if (startsWord)
                result.Append('-');

            result.Append(char.ToLowerInvariant(c));
            previous = c;
        }

        return result.ToString();
    }

    /// <summary>Returns <c>https://host/path/apps/&lt;appId&gt;/</c> for an acceptable configuration, or null when the feature is off (blank site) or the configuration is not acceptable.</summary>
    public static Uri? BaseAddress(string? baseUrl, string? appId)
    {
        if (string.IsNullOrWhiteSpace(baseUrl) || Problem(baseUrl, appId) is not null)
            return null;

        return new Uri($"{baseUrl.Trim().TrimEnd('/')}/apps/{appId!.Trim()}/");
    }

    /// <summary>Returns the app name of a base address built by <see cref="BaseAddress"/> (the last path segment, <c>apps/&lt;appId&gt;/</c>), which is what the downloaded files must name as their <c>appId</c>; null when the address has no such segment.</summary>
    public static string? AppIdOf(Uri baseAddress)
    {
        var segments = baseAddress.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
        return segments.Length >= 2 && segments[^2] == "apps" ? segments[^1] : null;
    }

    private static string? SiteProblem(string? baseUrl)
    {
        if (string.IsNullOrWhiteSpace(baseUrl))
            return null;

        if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps)
            return "must be an absolute https address";

        if (!string.IsNullOrEmpty(uri.UserInfo) || !string.IsNullOrEmpty(uri.Query) || !string.IsNullOrEmpty(uri.Fragment))
            return "must not contain credentials, a query or a fragment";

        return null;
    }

    private static bool IsAppId(string? appId)
    {
        if (string.IsNullOrWhiteSpace(appId) || appId.Trim() is not { Length: > 0 and <= MaxAppIdLength } id)
            return false;

        return id.Split('-').All(part => part.Length > 0 && part.All(c => char.IsAsciiLetterLower(c) || char.IsAsciiDigit(c)));
    }
}
