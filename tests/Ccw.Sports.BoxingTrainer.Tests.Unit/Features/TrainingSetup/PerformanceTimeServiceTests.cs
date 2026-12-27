using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Execution;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Support;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.TrainingSetup;

/// <summary>Checks defaults, bounded saves and one-time conversion from the former base/per-strike preferences.</summary>
[TestFixture]
public sealed class PerformanceTimeServiceTests
{
    [Test]
    public void MissingValues_UseTheNeutralMultiplierWithoutWritingPreferences()
    {
        var settings = new InMemorySettings();
        var service = new PerformanceTimeService(settings);

        Assert.That(service.Handle(new GetPerformanceTimeMultiplierQuery()), Is.EqualTo(PerformanceTimeMultiplier.DefaultPercent));
        Assert.That(settings.Values, Is.Empty);
    }

    [Test]
    public void LegacyTimingValues_AreConvertedOnceToTheClosestMultiplier()
    {
        var settings = new InMemorySettings();
        settings.SetInt(CallPauseSettingsKeys.BaseMilliseconds, 1500);
        settings.SetInt(CallPauseSettingsKeys.PerStrikeMilliseconds, 500);
        var service = new PerformanceTimeService(settings);

        var migrated = service.Handle(new GetPerformanceTimeMultiplierQuery());
        settings.SetInt(CallPauseSettingsKeys.BaseMilliseconds, CallPause.MaximumBaseMilliseconds);

        Assert.Multiple(() =>
        {
            Assert.That(migrated, Is.EqualTo(160));
            Assert.That(new PerformanceTimeService(settings).Handle(new GetPerformanceTimeMultiplierQuery()), Is.EqualTo(160),
                "the migrated multiplier survives reopening the settings service");
        });
    }

    [Test]
    public void MaximumLegacyTiming_IsClampedAndKeepsUnrelatedPreferences()
    {
        var settings = new InMemorySettings();
        settings.SetInt(CallPauseSettingsKeys.BaseMilliseconds, CallPause.MaximumBaseMilliseconds);
        settings.SetInt(CallPauseSettingsKeys.PerStrikeMilliseconds, CallPause.MaximumPerStrikeMilliseconds);
        settings.SetInt("unrelated-preference", 42);
        var service = new PerformanceTimeService(settings);

        var migrated = service.Handle(new GetPerformanceTimeMultiplierQuery());

        Assert.Multiple(() =>
        {
            Assert.That(migrated, Is.EqualTo(PerformanceTimeMultiplier.MaximumPercent));
            Assert.That(service.Handle(new GetPerformanceTimeMultiplierQuery()), Is.EqualTo(PerformanceTimeMultiplier.MaximumPercent));
            Assert.That(settings.GetInt("unrelated-preference", 0), Is.EqualTo(42));
            Assert.That(settings.GetInt(CallPauseSettingsKeys.BaseMilliseconds, 0), Is.EqualTo(CallPause.MaximumBaseMilliseconds));
            Assert.That(settings.GetInt(CallPauseSettingsKeys.PerStrikeMilliseconds, 0), Is.EqualTo(CallPause.MaximumPerStrikeMilliseconds));
        });
    }

    [Test]
    public void Save_ClampsTheMultiplierToItsSupportedRange()
    {
        var service = new PerformanceTimeService(new InMemorySettings());

        Assert.That(service.Handle(new SavePerformanceTimeMultiplierCommand(int.MaxValue)), Is.EqualTo(PerformanceTimeMultiplier.MaximumPercent));
    }
}
