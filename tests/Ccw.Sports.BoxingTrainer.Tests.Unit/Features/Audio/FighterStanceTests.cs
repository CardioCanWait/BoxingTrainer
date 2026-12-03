using Ccw.Foundation.Abstractions;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services;
using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Techniques;
using NSubstitute;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Audio;

/// <summary>Pins how the stance is parsed, stored (<see cref="FighterStanceService"/>) and turned into a side (<see cref="PureFighterStance"/>).</summary>
[TestFixture]
public sealed class FighterStanceTests
{
    [TestCase(null, FighterStance.Orthodox)]
    [TestCase("", FighterStance.Orthodox)]
    [TestCase("Southpaw", FighterStance.Orthodox)]
    [TestCase("southpaw", FighterStance.Southpaw)]
    [TestCase("orthodox", FighterStance.Orthodox)]
    public void Parse_UnknownTextIsOrthodox(string? stored, FighterStance expected) =>
        Assert.That(PureFighterStance.Parse(stored), Is.EqualTo(expected));

    [TestCase(true, FighterStance.Orthodox, StanceOrientation.Original, true)]
    [TestCase(false, FighterStance.Orthodox, StanceOrientation.Original, false)]
    [TestCase(true, FighterStance.Southpaw, StanceOrientation.Original, false)]
    [TestCase(false, FighterStance.Southpaw, StanceOrientation.Original, true)]
    [TestCase(true, FighterStance.Orthodox, StanceOrientation.Switched, false)]
    [TestCase(true, FighterStance.Southpaw, StanceOrientation.Switched, true)]
    public void IsLeft_FollowsStanceAndSwitch(bool isLead, FighterStance stance, StanceOrientation orientation, bool expected) =>
        Assert.That(PureFighterStance.IsLeft(isLead, stance, orientation), Is.EqualTo(expected));

    [Test]
    public void Service_SavesTheStoredText()
    {
        var settings = Substitute.For<ISettings>();
        var service = new FighterStanceService(settings);

        var saved = service.Handle(new SaveFighterStanceCommand(FighterStance.Southpaw));

        Assert.That(saved, Is.EqualTo(FighterStance.Southpaw));
        settings.Received().SetString(StanceSettingsKeys.Stance, "southpaw");
    }

    [Test]
    public void Service_ReadsTheStoredText()
    {
        var settings = Substitute.For<ISettings>();
        settings.GetString(StanceSettingsKeys.Stance, Arg.Any<string>()).Returns("southpaw");

        Assert.That(new FighterStanceService(settings).Handle(new GetFighterStanceQuery()), Is.EqualTo(FighterStance.Southpaw));
    }
}
