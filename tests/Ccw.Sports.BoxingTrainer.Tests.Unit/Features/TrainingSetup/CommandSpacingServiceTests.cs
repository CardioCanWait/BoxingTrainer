using Ccw.Foundation.Abstractions;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Support;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.TrainingSetup;

/// <summary>Verifies the persisted default, step rounding and bounds of the coach command pause preference.</summary>
[TestFixture]
public sealed class CommandSpacingServiceTests
{
    [Test]
    public void MissingPreference_DefaultsToNonzeroPause()
    {
        Assert.That(new CommandSpacingService(new InMemorySettings()).Handle(new GetCommandSpacingQuery()), Is.EqualTo(250));
    }

    [TestCase(126, 150)]
    [TestCase(-100, 0)]
    [TestCase(1500, 1000)]
    public void Save_NormalizesAndPersistsTheValue(int input, int expected)
    {
        var settings = new InMemorySettings();
        var service = new CommandSpacingService(settings);

        Assert.That(service.Handle(new SaveCommandSpacingCommand(input)), Is.EqualTo(expected));
        Assert.That(service.Handle(new GetCommandSpacingQuery()), Is.EqualTo(expected));
    }

    [TestCase(25, 50)]
    [TestCase(75, 100)]
    [TestCase(1200, 1000)]
    public void Read_NormalizesLegacyOrCorruptStoredValues(int stored, int expected)
    {
        var settings = new InMemorySettings();
        settings.Values[CommandSpacingSettingsKeys.PauseMilliseconds] = stored;

        Assert.That(new CommandSpacingService(settings).Handle(new GetCommandSpacingQuery()), Is.EqualTo(expected));
    }
}
