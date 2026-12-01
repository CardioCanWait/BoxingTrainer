namespace Ccw.Sports.BoxingTrainer.Primitives.Features.AppUpdate;

/// <summary>
/// Builds the links that open the app's own listing in the store the build belongs to (<c>google</c>, <c>samsung</c>, <c>huawei</c> or <c>apple</c>, the names of the store flavors), in the
/// order they should be tried: the store app's own link first, then the public web page for devices where the store app does not handle it. Links need identifiers that are
/// checked here (an Android package name; the numeric App Store id), and a store whose identifier is missing or malformed gets no links, so the Update button reports "could
/// not open" instead of opening something wrong. Platform calls (opening a link) stay in the adapter.
/// </summary>
public static class PureStoreListingLinks
{
    /// <summary>Returns the listing links in the order to try them; empty when the store is unknown or its identifier is missing.</summary>
    /// <param name="store">The store flavor name, case-insensitive.</param>
    /// <param name="packageName">The Android package name (the iOS bundle id is not used).</param>
    /// <param name="appleAppId">The numeric App Store id, digits only; needed for <c>apple</c>.</param>
    /// <param name="appGalleryAppId">The AppGallery Connect app id, with or without the leading <c>C</c>; optional for <c>huawei</c>.</param>
    public static IReadOnlyList<Uri> Build(string? store, string? packageName, string? appleAppId, string? appGalleryAppId)
    {
        var links = new List<string>();
        switch (store?.Trim().ToLowerInvariant())
        {
            case "google" when IsPackageName(packageName):
                links.Add($"market://details?id={packageName}");
                links.Add($"https://play.google.com/store/apps/details?id={packageName}");
                break;
            case "samsung" when IsPackageName(packageName):
                links.Add($"samsungapps://ProductDetail/{packageName}");
                links.Add($"https://galaxystore.samsung.com/detail/{packageName}");
                break;
            case "huawei" when IsPackageName(packageName):
                links.Add($"appmarket://details?id={packageName}");
                if (GalleryId(appGalleryAppId) is { } galleryId)
                    links.Add($"https://appgallery.huawei.com/app/C{galleryId}");
                break;
            case "apple" when IsDigits(appleAppId):
                links.Add($"itms-apps://apps.apple.com/app/id{appleAppId!.Trim()}");
                links.Add($"https://apps.apple.com/app/id{appleAppId.Trim()}");
                break;
        }

        return links.Select(link => new Uri(link)).ToList();
    }

    /// <summary>True when <paramref name="name"/> looks like an Android package name (dot-separated parts of letters, digits and underscores, each starting with a letter).</summary>
    public static bool IsPackageName(string? name) =>
        !string.IsNullOrWhiteSpace(name)
        && name.Length <= 255
        && name.Split('.') is { Length: >= 2 } parts
        && parts.All(part => part.Length > 0 && char.IsAsciiLetter(part[0]) && part.All(c => char.IsAsciiLetterOrDigit(c) || c == '_'));

    private static bool IsDigits(string? value) =>
        !string.IsNullOrWhiteSpace(value) && value.Trim() is { Length: <= 20 } trimmed && trimmed.All(char.IsAsciiDigit);

    private static string? GalleryId(string? value)
    {
        var trimmed = value?.Trim();
        if (trimmed is { Length: > 0 } && (trimmed[0] is 'C' or 'c'))
            trimmed = trimmed[1..];

        return IsDigits(trimmed) ? trimmed : null;
    }
}
