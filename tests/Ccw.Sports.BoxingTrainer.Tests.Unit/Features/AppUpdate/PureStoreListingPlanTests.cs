using Ccw.Sports.BoxingTrainer.Primitives.Features.AppUpdate;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.AppUpdate;

/// <summary>
/// Verifies which store the Android Update button opens and in which order: the installer's store first (a known store with its own link, any other store with the generic market link restricted to it, so a
/// store such as Xiaomi's works without a special case), then the store of the build flavor; every store app link is pinned to its package so no chooser appears; a missing or malformed installer falls back to the
/// flavor store.
/// </summary>
[TestFixture]
public sealed class PureStoreListingPlanTests
{
    private const string Package = "com.cardiocanwait.sample";
    private const string Play = "com.android.vending";
    private const string Galaxy = "com.sec.android.app.samsungapps";
    private const string Gallery = "com.huawei.appmarket";
    private const string Xiaomi = "com.xiaomi.mipicks";

    private static string[] Plan(string? installer, string? flavor, string? gallery = null) =>
        PureStoreListingPlan.BuildAndroid(installer, flavor, Package, gallery).Select(link => $"{link.StorePackage ?? "any"} -> {link.Link.OriginalString}").ToArray();

    [Test]
    public void An_app_installed_from_Google_Play_opens_Play_directly_and_falls_back_to_the_web_page()
    {
        Assert.That(Plan(Play, "google"), Is.EqualTo(new[]
        {
            $"{Play} -> market://details?id={Package}",
            $"any -> https://play.google.com/store/apps/details?id={Package}"
        }), "the flavor store is the same store, so nothing is listed twice");
    }

    [Test]
    public void An_app_installed_from_the_Galaxy_Store_opens_it_first_then_the_flavor_store()
    {
        Assert.That(Plan(Galaxy, "google"), Is.EqualTo(new[]
        {
            $"{Galaxy} -> samsungapps://ProductDetail/{Package}",
            $"any -> https://galaxystore.samsung.com/detail/{Package}",
            $"{Play} -> market://details?id={Package}",
            $"any -> https://play.google.com/store/apps/details?id={Package}"
        }));
    }

    [Test]
    public void An_app_installed_from_AppGallery_opens_it_and_adds_the_web_page_when_the_gallery_id_is_known()
    {
        Assert.That(Plan(Gallery, "huawei", "123456"), Is.EqualTo(new[]
        {
            $"{Gallery} -> appmarket://details?id={Package}",
            "any -> https://appgallery.huawei.com/app/C123456"
        }));
        Assert.That(Plan(Gallery, "huawei"), Is.EqualTo(new[] { $"{Gallery} -> appmarket://details?id={Package}" }));
    }

    [Test]
    public void A_store_we_have_no_special_case_for_gets_the_generic_market_link_pinned_to_that_store_app()
    {
        // Xiaomi's GetApps ("Mi App Mall") answers market://details: it works with no store-specific logic.
        Assert.That(Plan(Xiaomi, "google"), Is.EqualTo(new[]
        {
            $"{Xiaomi} -> market://details?id={Package}",
            $"{Play} -> market://details?id={Package}",
            $"any -> https://play.google.com/store/apps/details?id={Package}"
        }));
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    [TestCase("nodots")]
    [TestCase("com..broken")]
    [TestCase("com.evil&x=1.store")]
    [TestCase("not a package")]
    public void A_missing_or_malformed_installer_falls_back_to_the_flavor_store_pinned_to_its_app(string? installer)
    {
        Assert.That(Plan(installer, "google"), Is.EqualTo(new[]
        {
            $"{Play} -> market://details?id={Package}",
            $"any -> https://play.google.com/store/apps/details?id={Package}"
        }));
        Assert.That(Plan(installer, "samsung")[0], Is.EqualTo($"{Galaxy} -> samsungapps://ProductDetail/{Package}"));
    }

    [Test]
    public void The_installer_wins_over_the_flavor_and_the_flavor_is_never_dropped()
    {
        var plan = Plan(Xiaomi, "samsung");

        Assert.Multiple(() =>
        {
            Assert.That(plan[0], Is.EqualTo($"{Xiaomi} -> market://details?id={Package}"));
            Assert.That(plan, Does.Contain($"{Galaxy} -> samsungapps://ProductDetail/{Package}"));
        });
    }

    [Test]
    public void Every_link_to_a_store_app_is_pinned_to_a_store_package_and_only_web_pages_are_not()
    {
        foreach (var installer in new string?[] { null, Play, Galaxy, Gallery, Xiaomi })
        foreach (var flavor in new[] { "google", "samsung", "huawei" })
        {
            foreach (var link in PureStoreListingPlan.BuildAndroid(installer, flavor, Package, "123456"))
                Assert.That(link.StorePackage is null, Is.EqualTo(link.Link.Scheme is "http" or "https"), $"{installer}/{flavor}: {link.Link.OriginalString}");
        }
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("nokia")]
    [TestCase("apple")]
    public void Without_a_usable_installer_or_flavor_there_is_nothing_to_open(string? flavor)
    {
        Assert.That(PureStoreListingPlan.BuildAndroid(null, flavor, Package, null), Is.Empty);
        Assert.That(PureStoreListingPlan.BuildAndroid(Play, flavor, "not a package", null), Is.Empty);
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("nokia")]
    [TestCase("apple")]
    public void A_usable_installer_still_opens_its_store_when_the_flavor_is_missing_or_unknown(string? flavor)
    {
        Assert.That(Plan(Xiaomi, flavor), Is.EqualTo(new[] { $"{Xiaomi} -> market://details?id={Package}" }));
        Assert.That(Plan(Play, flavor), Is.EqualTo(new[]
        {
            $"{Play} -> market://details?id={Package}",
            $"any -> https://play.google.com/store/apps/details?id={Package}"
        }));
    }

    [Test]
    public void The_installer_is_ignored_when_the_apps_own_package_name_is_unusable()
    {
        Assert.That(PureStoreListingPlan.BuildAndroid(Xiaomi, "google", null, null), Is.Empty, "no package name to put in a link");
    }
}
