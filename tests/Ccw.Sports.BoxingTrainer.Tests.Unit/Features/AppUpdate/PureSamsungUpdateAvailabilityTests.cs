using Ccw.Sports.BoxingTrainer.Primitives.Features.AppUpdate;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.AppUpdate;

/// <summary>Verifies that Samsung's operator-managed version name and code enable availability together or remain disabled together.</summary>
[TestFixture]
public sealed class PureSamsungUpdateAvailabilityTests
{
    [TestCase("", "520")]
    [TestCase("0.0.0", "520")]
    [TestCase("1.2.0", "0")]
    [TestCase("bad", "520")]
    [TestCase("1.2.0", "bad")]
    public void An_empty_invalid_or_partial_pair_is_not_available(string version, string versionCode) =>
        Assert.That(PureSamsungUpdateAvailability.Create(version, versionCode, 100), Is.Null);

    [Test]
    public void A_complete_pair_becomes_the_store_availability()
    {
        var result = PureSamsungUpdateAvailability.Create("1.2.0", "520", 100);

        Assert.That(result, Is.EqualTo(new StoreUpdateAvailability("samsung", "1.2.0", 520, 100)));
    }
}
