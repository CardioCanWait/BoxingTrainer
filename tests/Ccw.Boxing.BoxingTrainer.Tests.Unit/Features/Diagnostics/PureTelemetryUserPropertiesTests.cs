using Ccw.Boxing.BoxingTrainer.Primitives.Features.Diagnostics;
using NUnit.Framework;

namespace Ccw.Boxing.BoxingTrainer.Tests.Unit.Features.Diagnostics;

/// <summary>
/// Guards the telemetry user-property contract: analytics segments by store, ads mode and environment, so the key
/// names must stay stable and every value must be explicit (an unknown environment must never default to prod).
/// </summary>
[TestFixture]
public sealed class PureTelemetryUserPropertiesTests
{
    [Test]
    public void Create_ReportsStoreAdsModeAndEnvironmentUnderStableKeys()
    {
        var properties = PureTelemetryUserProperties.Create("samsung", "admob", "dev");

        Assert.That(properties, Is.EquivalentTo(new Dictionary<string, string>
        {
            ["store_flavor"] = "samsung",
            ["ads_mode"] = "admob",
            ["environment"] = "dev",
        }));
    }

    [Test]
    public void Create_DistinguishesDevFromProd()
    {
        var dev = PureTelemetryUserProperties.Create("google", "admob", "dev");
        var prod = PureTelemetryUserProperties.Create("google", "admob", "prod");

        Assert.That(dev[PureTelemetryUserProperties.EnvironmentKey], Is.Not.EqualTo(prod[PureTelemetryUserProperties.EnvironmentKey]));
    }

    [TestCase(null, "admob", "dev")]
    [TestCase("google", "", "dev")]
    [TestCase("google", "admob", " ")]
    public void Create_RejectsBlankValues_SoNothingIsReportedImplicitly(string? store, string? adsMode, string? environment)
    {
        Assert.That(
            () => PureTelemetryUserProperties.Create(store!, adsMode!, environment!),
            Throws.InstanceOf<ArgumentException>());
    }
}
