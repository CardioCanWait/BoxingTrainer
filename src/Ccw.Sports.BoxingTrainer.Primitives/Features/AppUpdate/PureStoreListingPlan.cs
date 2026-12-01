namespace Ccw.Sports.BoxingTrainer.Primitives.Features.AppUpdate;

/// <summary>
/// Decides, on Android, which store the Update button opens and in which order the ways of opening it are tried. The store the app was installed from comes first, because that is the store that will
/// update it: a known installer (Google Play, Galaxy Store, AppGallery) opens with its own link, and any other installer (a store we have no special case for, such as Xiaomi's GetApps) gets the generic
/// <c>market://details</c> link restricted to that very store app, which most Android stores answer, so a new store works without a change here. Last comes the store of the build flavor
/// (<see cref="PureStoreListingLinks"/>), which is also what is used when the installer is unknown or missing (a sideloaded or test build, or an installer that was removed since): the Update button then still
/// does something sensible instead of nothing. Every store app link is restricted to its package, so Xiaomi's habit of offering a chooser between Google Play and its own store never shows. The caller tries the
/// returned links in order and stops at the first that opens; a link whose store app is not installed simply does not open, so listing a store that may be absent is safe.
/// </summary>
public static class PureStoreListingPlan
{
    /// <summary>Package of the Google Play store app.</summary>
    public const string GooglePlayPackage = "com.android.vending";

    /// <summary>Package of the Samsung Galaxy Store app.</summary>
    public const string GalaxyStorePackage = "com.sec.android.app.samsungapps";

    /// <summary>Package of the Huawei AppGallery app.</summary>
    public const string AppGalleryPackage = "com.huawei.appmarket";

    /// <summary>
    /// Returns the links to try, best first.
    /// </summary>
    /// <param name="installerPackage">The package that installed the app as the platform reports it; may be null, blank or not a store.</param>
    /// <param name="flavorStore">The store flavor of the build (<c>google</c>, <c>samsung</c>, <c>huawei</c>).</param>
    /// <param name="packageName">The app's own Android package name.</param>
    /// <param name="appGalleryAppId">The AppGallery Connect app id, optional, for the Huawei web page.</param>
    public static IReadOnlyList<StoreLink> BuildAndroid(string? installerPackage, string? flavorStore, string? packageName, string? appGalleryAppId)
    {
        var plan = new List<StoreLink>();
        var installer = PureStoreListingLinks.IsPackageName(installerPackage) ? installerPackage : null;

        if (installer is not null && StoreOfInstaller(installer) is { } installerStore)
            AddStore(plan, installerStore, packageName, appGalleryAppId);
        else if (installer is not null && PureStoreListingLinks.IsPackageName(packageName))
            Add(plan, new StoreLink(new Uri($"market://details?id={packageName}"), installer));

        AddStore(plan, flavorStore, packageName, appGalleryAppId);
        return plan;
    }

    /// <summary>Resolves a recognized Android store installer to its store identifier.</summary>
    public static string? StoreFromInstaller(string? installerPackage)
    {
        if (!PureStoreListingLinks.IsPackageName(installerPackage))
            return null;
        return StoreOfInstaller(installerPackage!);
    }

    private static string? StoreOfInstaller(string installer) => installer switch
    {
        GooglePlayPackage => "google",
        GalaxyStorePackage => "samsung",
        AppGalleryPackage => "huawei",
        _ => null
    };

    private static string? StorePackageOf(string? store) => store?.Trim().ToLowerInvariant() switch
    {
        "google" => GooglePlayPackage,
        "samsung" => GalaxyStorePackage,
        "huawei" => AppGalleryPackage,
        _ => null
    };

    private static void AddStore(List<StoreLink> plan, string? store, string? packageName, string? appGalleryAppId)
    {
        var storePackage = StorePackageOf(store);
        foreach (var link in PureStoreListingLinks.Build(store, packageName, null, appGalleryAppId))
            Add(plan, new StoreLink(link, link.Scheme is "http" or "https" ? null : storePackage));
    }

    private static void Add(List<StoreLink> plan, StoreLink link)
    {
        if (!plan.Contains(link))
            plan.Add(link);
    }
}
