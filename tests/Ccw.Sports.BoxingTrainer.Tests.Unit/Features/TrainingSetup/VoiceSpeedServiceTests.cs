using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Support;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.TrainingSetup;

/// <summary>Verifies the persisted default, step rounding and bounds of the coach voice speed preference.</summary>
[TestFixture]
public sealed class VoiceSpeedServiceTests
{
    [Test]
    public void MissingPreference_DefaultsToTenPercentFaster() =>
        Assert.That(new VoiceSpeedService(new InMemorySettings()).Handle(new GetVoiceSpeedQuery()), Is.EqualTo(110));

    [TestCase(123, 125)]
    [TestCase(50, 100)]
    [TestCase(400, 135)]
    public void Save_NormalizesAndPersistsTheValue(int input, int expected)
    {
        var service = new VoiceSpeedService(new InMemorySettings());

        Assert.That(service.Handle(new SaveVoiceSpeedCommand(input)), Is.EqualTo(expected));
        Assert.That(service.Handle(new GetVoiceSpeedQuery()), Is.EqualTo(expected));
    }

    [TestCase(30, 100)]
    [TestCase(133, 135)]
    [TestCase(900, 135)]
    public void Read_NormalizesLegacyOrCorruptStoredValues(int stored, int expected)
    {
        var settings = new InMemorySettings();
        settings.Values[VoiceSpeedSettingsKeys.SpeedPercent] = stored;

        Assert.That(new VoiceSpeedService(settings).Handle(new GetVoiceSpeedQuery()), Is.EqualTo(expected));
    }
}
