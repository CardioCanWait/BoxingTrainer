namespace Ccw.Boxing.BoxingTrainer.Primitives.Features.Language;

/// <summary>
/// Decides which flag the drawer's language row shows. The shared language picker (Foundation.Language) owns the
/// culture-to-flag table and maps the "system default" entry to a globe; the drawer must instead show the flag of the
/// language that is really in effect. This module is the deterministic part of that: an explicit choice is mapped
/// directly, and the device UI culture (for example "en-US", "zh-CN", "iw") is reduced to the closest supported
/// culture code before it is looked up. The lookup itself is passed in, so the picker's table stays the single source
/// of truth and this module needs no reference to the Foundation package.
/// </summary>
public static class PureLanguageFlag
{
    /// <summary>
    /// Returns the flag for the selected language, or, when <paramref name="selectedCultureCode"/> is empty
    /// (system default), for the best match of <paramref name="systemCultureName"/>. Returns
    /// <paramref name="fallback"/> when nothing matches.
    /// </summary>
    /// <param name="selectedCultureCode">Culture code chosen in the picker; empty means "system default".</param>
    /// <param name="systemCultureName">UI culture name of the device, for example "pt-BR" or "zh-Hans-CN".</param>
    /// <param name="flagFor">The picker's culture-code to flag mapping; returns <paramref name="fallback"/> for unmapped codes.</param>
    /// <param name="fallback">The flag the mapping uses for unmapped codes (the globe).</param>
    public static string Resolve(string selectedCultureCode, string systemCultureName, Func<string, string> flagFor, string fallback)
    {
        if (!string.IsNullOrWhiteSpace(selectedCultureCode))
        {
            return flagFor(selectedCultureCode);
        }

        foreach (var candidate in Candidates(systemCultureName))
        {
            var flag = flagFor(candidate);
            if (flag != fallback)
            {
                return flag;
            }
        }

        return fallback;
    }

    /// <summary>Culture codes to try for a device culture name, most specific first.</summary>
    public static IReadOnlyList<string> Candidates(string systemCultureName)
    {
        if (string.IsNullOrWhiteSpace(systemCultureName))
        {
            return [];
        }

        var parts = systemCultureName.Split('-', '_');
        var language = parts[0].ToLowerInvariant() switch
        {
            "iw" => "he",
            "in" => "id",
            "tl" => "fil",
            "no" or "nn" => "nb",
            var other => other,
        };

        var candidates = new List<string> { systemCultureName.Replace('_', '-') };
        if (language == "zh")
        {
            var traditional = parts.Skip(1).Any(p =>
                p.Equals("Hant", StringComparison.OrdinalIgnoreCase)
                || p.Equals("TW", StringComparison.OrdinalIgnoreCase)
                || p.Equals("HK", StringComparison.OrdinalIgnoreCase)
                || p.Equals("MO", StringComparison.OrdinalIgnoreCase));
            candidates.Add(traditional ? "zh-Hant" : "zh-Hans");
        }

        candidates.Add(language);
        return candidates;
    }
}
