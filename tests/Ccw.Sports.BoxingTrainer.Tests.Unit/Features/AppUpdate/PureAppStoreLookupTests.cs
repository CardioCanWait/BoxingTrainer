using Ccw.Sports.BoxingTrainer.Primitives.Features.AppUpdate;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.AppUpdate;

/// <summary>Verifies safe Apple storefront response parsing and country-code normalization.</summary>
[TestFixture]
public sealed class PureAppStoreLookupTests
{
    [Test]
    public void It_returns_only_the_matching_bundle_version_and_handles_null_results()
    {
        const string response = """{"results":[{"bundleId":"other.app","version":"9.0"},{"bundleId":"com.example.app","version":"1.2.3"}]}""";

        Assert.Multiple(() =>
        {
            Assert.That(PureAppStoreLookup.ParseVersion(response, "com.example.app"), Is.EqualTo("1.2.3"));
            Assert.That(PureAppStoreLookup.ParseVersion("{\"results\":null}", "com.example.app"), Is.Null);
            Assert.That(PureAppStoreLookup.ParseVersion(response, "missing.app"), Is.Null);
            Assert.That(PureAppStoreLookup.ParseVersion("invalid", "com.example.app"), Is.Null);
        });
    }

    [Test]
    public void It_builds_a_storefront_lookup_with_a_unique_cache_key()
    {
        var uri = PureAppStoreLookup.BuildLookupUri("com.example.app", "US", "request-123");

        Assert.That(Uri.UnescapeDataString(uri.Query), Is.EqualTo("?bundleId=com.example.app&country=US&entity=software&_=request-123"));
    }

    [TestCase(" xks ", "XK")]
    [TestCase("usa", "US")]
    [TestCase("us", "US")]
    [TestCase("??", null)]
    [TestCase(null, null)]
    public void It_normalizes_Apple_storefront_country_codes(string? storefrontCountryCode, string? expected) =>
        Assert.That(PureAppStoreLookup.ToCountryCode(storefrontCountryCode), Is.EqualTo(expected));
}
