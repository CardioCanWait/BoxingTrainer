using System.Globalization;
using System.Text.Json;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.AppUpdate;

/// <summary>Normalizes Apple storefront country identifiers and safely selects this app's version from a public App Store lookup response.</summary>
public static class PureAppStoreLookup
{
    private static readonly IReadOnlyDictionary<string, string> CountryCodes = BuildCountryCodes();

    /// <summary>Builds a cache-busted public App Store lookup URI for this app and storefront.</summary>
    public static Uri BuildLookupUri(string bundleId, string country, string cacheKey)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(bundleId);
        ArgumentException.ThrowIfNullOrWhiteSpace(country);
        ArgumentException.ThrowIfNullOrWhiteSpace(cacheKey);

        return new Uri($"https://itunes.apple.com/lookup?bundleId={Uri.EscapeDataString(bundleId)}&country={Uri.EscapeDataString(country)}&entity=software&_={Uri.EscapeDataString(cacheKey)}");
    }

    /// <summary>Converts a StoreKit alpha-3 country code to the country code accepted by the public lookup endpoint.</summary>
    public static string? ToCountryCode(string? storefrontCountryCode)
    {
        if (string.IsNullOrWhiteSpace(storefrontCountryCode))
            return null;

        var country = storefrontCountryCode.Trim();
        if (country.Length == 2)
        {
            var alpha2 = country.ToUpperInvariant();
            return CountryCodes.Values.Contains(alpha2, StringComparer.OrdinalIgnoreCase) ? alpha2 : null;
        }

        return country.Length == 3 && CountryCodes.TryGetValue(country, out var twoLetterCode)
            ? twoLetterCode
            : null;
    }

    /// <summary>Returns a nonempty version only from an entry whose bundle identifier matches the requested app.</summary>
    public static string? ParseVersion(string? responseJson, string? bundleId)
    {
        if (string.IsNullOrWhiteSpace(responseJson) || string.IsNullOrWhiteSpace(bundleId))
            return null;

        try
        {
            using var document = JsonDocument.Parse(responseJson);
            if (document.RootElement.ValueKind != JsonValueKind.Object
                || !document.RootElement.TryGetProperty("results", out var results)
                || results.ValueKind != JsonValueKind.Array)
                return null;

            foreach (var result in results.EnumerateArray())
            {
                if (result.ValueKind != JsonValueKind.Object
                    || !result.TryGetProperty("bundleId", out var listedBundleId)
                    || !string.Equals(listedBundleId.GetString(), bundleId, StringComparison.OrdinalIgnoreCase)
                    || !result.TryGetProperty("version", out var versionElement))
                    continue;

                var version = versionElement.GetString();
                if (!string.IsNullOrWhiteSpace(version))
                    return version;
            }
        }
        catch (JsonException)
        {
            return null;
        }
        catch (InvalidOperationException)
        {
            return null;
        }

        return null;
    }

    private static IReadOnlyDictionary<string, string> BuildCountryCodes()
    {
        var countryCodes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var culture in CultureInfo.GetCultures(CultureTypes.SpecificCultures))
        {
            try
            {
                var region = new RegionInfo(culture.Name);
                countryCodes.TryAdd(region.ThreeLetterISORegionName, region.TwoLetterISORegionName);
            }
            catch (ArgumentException)
            {
                // A malformed or unsupported culture cannot provide an App Store country mapping.
            }
        }

        // StoreKit uses Apple's XKS storefront identifier for Kosovo, which is not an ISO alpha-3 region in .NET.
        countryCodes["XKS"] = "XK";
        return countryCodes;
    }
}
