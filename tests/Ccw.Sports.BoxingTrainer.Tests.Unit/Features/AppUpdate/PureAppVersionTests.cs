using Ccw.Sports.BoxingTrainer.Domain.Features.AppUpdate;
using Ccw.Sports.BoxingTrainer.Primitives.Features.AppUpdate;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.AppUpdate;

/// <summary>Verifies that only plain MAJOR.MINOR.PATCH text becomes a version, and that versions compare numerically part by part.</summary>
[TestFixture]
public sealed class PureAppVersionTests
{
    [TestCase("1.30.18116", 1, 30, 18116)]
    [TestCase("v3.2.5116", 3, 2, 5116)]
    [TestCase("V0.0.0", 0, 0, 0)]
    [TestCase("  2.0.1  ", 2, 0, 1)]
    public void A_valid_version_is_parsed(string text, int major, int minor, int patch)
    {
        Assert.That(PureAppVersion.TryParse(text, out var version), Is.True);
        Assert.That(version, Is.EqualTo(new AppVersion(major, minor, patch)));
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    [TestCase("1.2")]
    [TestCase("1.2.3.4")]
    [TestCase("1.2.3-beta")]
    [TestCase("1.2.x")]
    [TestCase("1..3")]
    [TestCase("-1.2.3")]
    [TestCase("+1.2.3")]
    [TestCase("1,2,3")]
    [TestCase("1.2.9999999999")]
    public void Anything_else_is_not_a_version(string? text)
    {
        Assert.That(PureAppVersion.TryParse(text, out _), Is.False);
    }

    [Test]
    public void Versions_compare_numerically_not_as_text()
    {
        Assert.Multiple(() =>
        {
            Assert.That(new AppVersion(1, 9, 0) < new AppVersion(1, 10, 0), Is.True);
            Assert.That(new AppVersion(2, 0, 0) > new AppVersion(1, 99, 99999), Is.True);
            Assert.That(new AppVersion(1, 2, 3) >= new AppVersion(1, 2, 3), Is.True);
            Assert.That(new AppVersion(1, 2, 3) <= new AppVersion(1, 2, 3), Is.True);
            Assert.That(new AppVersion(1, 2, 3) > new AppVersion(1, 2, 3), Is.False);
            Assert.That(new AppVersion(1, 2, 3).ToString(), Is.EqualTo("1.2.3"));
        });
    }
}
