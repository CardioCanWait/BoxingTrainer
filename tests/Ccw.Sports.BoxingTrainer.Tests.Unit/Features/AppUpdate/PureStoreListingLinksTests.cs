using Ccw.Sports.BoxingTrainer.Primitives.Features.AppUpdate;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.AppUpdate;

/// <summary>
/// Verifies the store listing links per store flavor and that a missing or malformed identifier gives no link instead of a wrong one. The links are compared by
/// <see cref="Uri.OriginalString"/>, which is what the platform launcher hands to the store: <c>Uri.ToString()</c> would rewrite <c>market://details?id=x</c> to <c>market://details/?id=x</c>.
/// </summary>
[TestFixture]
public sealed class PureStoreListingLinksTests
{
    private const string Package = "com.cardiocanwait.sample";

    private static string[] Links(string? store, string? package = Package, string? apple = null, string? gallery = null) =>
        PureStoreListingLinks.Build(store, package, apple, gallery).Select(link => link.OriginalString).ToArray();

    [Test]
    public void Google_opens_Play_and_falls_back_to_its_web_page()
    {
        Assert.That(Links("google"), Is.EqualTo(new[]
        {
            "market://details?id=com.cardiocanwait.sample",
            "https://play.google.com/store/apps/details?id=com.cardiocanwait.sample"
        }));
    }

    [Test]
    public void Samsung_opens_the_Galaxy_Store_and_falls_back_to_its_web_page()
    {
        Assert.That(Links("Samsung"), Is.EqualTo(new[]
        {
            "samsungapps://ProductDetail/com.cardiocanwait.sample",
            "https://galaxystore.samsung.com/detail/com.cardiocanwait.sample"
        }));
    }

    [TestCase(null, new[] { "appmarket://details?id=com.cardiocanwait.sample" })]
    [TestCase("", new[] { "appmarket://details?id=com.cardiocanwait.sample" })]
    [TestCase("123456", new[] { "appmarket://details?id=com.cardiocanwait.sample", "https://appgallery.huawei.com/app/C123456" })]
    [TestCase("C123456", new[] { "appmarket://details?id=com.cardiocanwait.sample", "https://appgallery.huawei.com/app/C123456" })]
    [TestCase("c123456", new[] { "appmarket://details?id=com.cardiocanwait.sample", "https://appgallery.huawei.com/app/C123456" })]
    [TestCase("12 34", new[] { "appmarket://details?id=com.cardiocanwait.sample" })]
    public void Huawei_opens_AppGallery_and_adds_the_web_page_only_for_a_valid_gallery_id(string? galleryId, string[] expected)
    {
        Assert.That(Links("huawei", gallery: galleryId), Is.EqualTo(expected));
    }

    [Test]
    public void Apple_needs_the_numeric_App_Store_id()
    {
        Assert.Multiple(() =>
        {
            Assert.That(Links("apple", apple: "6741234567"), Is.EqualTo(new[] { "itms-apps://apps.apple.com/app/id6741234567", "https://apps.apple.com/app/id6741234567" }));
            Assert.That(Links("apple"), Is.Empty, "not listed yet: nothing to open");
            Assert.That(Links("apple", apple: "id12345"), Is.Empty);
            Assert.That(Links("apple", apple: "12/../34"), Is.Empty);
        });
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("nokia")]
    public void An_unknown_store_gets_no_links(string? store)
    {
        Assert.That(Links(store), Is.Empty);
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("nodots")]
    [TestCase("com.1bad.start")]
    [TestCase("com.bad name.app")]
    [TestCase("com.evil&x=1.app")]
    [TestCase("com..app")]
    public void A_missing_or_malformed_package_name_gets_no_Android_links(string? package)
    {
        Assert.Multiple(() =>
        {
            Assert.That(Links("google", package), Is.Empty);
            Assert.That(Links("samsung", package), Is.Empty);
            Assert.That(Links("huawei", package), Is.Empty);
        });
    }

    [TestCase("com.android.vending", "google")]
    [TestCase("com.sec.android.app.samsungapps", "samsung")]
    [TestCase("com.huawei.appmarket", "huawei")]
    [TestCase("com.xiaomi.mipicks", null)]
    [TestCase(null, null)]
    [TestCase("not a package", null)]
    public void StoreFromInstallerRecognizesOnlySupportedOriginStores(string? installer, string? expected) =>
        Assert.That(PureStoreListingPlan.StoreFromInstaller(installer), Is.EqualTo(expected));
}
