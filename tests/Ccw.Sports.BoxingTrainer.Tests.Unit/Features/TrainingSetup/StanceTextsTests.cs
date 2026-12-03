using System.Globalization;
using System.Text.RegularExpressions;
using Ccw.Foundation.Abstractions;
using Ccw.Foundation.Logging.Abstractions;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services;
using Ccw.Sports.BoxingTrainer.Domain.Audio;
using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Maui;
using Ccw.Sports.BoxingTrainer.Maui.Features.TrainingSetup.ViewModels;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Navigation;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Support;
using NSubstitute;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.TrainingSetup;

/// <summary>The stance choice and the written left and right that follow it: technique names, combinations and the punch guide.</summary>
[TestFixture]
public sealed partial class StanceTextsTests
{
    private InMemorySettings _settings = null!;
    private FighterStanceService _stances = null!;
    private WorkoutTexts _texts = null!;

    [SetUp]
    public void SetUp()
    {
        AppResources.Culture = CultureInfo.GetCultureInfo("en");
        _settings = new InMemorySettings();
        _stances = new FighterStanceService(_settings);
        _texts = new WorkoutTexts(_stances);
    }

    [TearDown]
    public void TearDown() => AppResources.Culture = null;

    [TestCase(FighterStance.Orthodox, "Left hook", "Right hook", "Left front kick")]
    [TestCase(FighterStance.Southpaw, "Right hook", "Left hook", "Right front kick")]
    public void TechniqueName_SaysTheSideOfTheStance(FighterStance stance, string leadHook, string rearHook, string leadTeep)
    {
        _stances.Handle(new SaveFighterStanceCommand(stance));

        Assert.That(
            (_texts.TechniqueName("lead-hook"), _texts.TechniqueName("rear-hook"), _texts.TechniqueName("lead-teep")),
            Is.EqualTo((leadHook, rearHook, leadTeep)));
    }

    [TestCase(FighterStance.Orthodox)]
    [TestCase(FighterStance.Southpaw)]
    public void TechniqueNames_NeverSayLeadOrRear(FighterStance stance)
    {
        _stances.Handle(new SaveFighterStanceCommand(stance));

        Assert.That(TechniqueCatalog.Default.All.Select(t => _texts.TechniqueName(t.Id)), Has.None.Matches<string>(name => LeadOrRear().IsMatch(name)));
    }

    [Test]
    public void TechniqueName_OfAStraightPunchFollowsTheStanceWhereTheLanguageNamesItsSide()
    {
        AppResources.Culture = CultureInfo.GetCultureInfo("pl");
        _stances.Handle(new SaveFighterStanceCommand(FighterStance.Southpaw));

        Assert.That((_texts.TechniqueName("jab"), _texts.TechniqueName("cross")), Is.EqualTo(("Prawy prosty", "Lewy prosty")));
    }

    [Test]
    public void MoveNames_ExchangeLeftAndRightAfterAStanceSwitch()
    {
        var drill = Drill("lead-hook", "switch-stance", "lead-hook");

        var names = _texts.MoveNames(drill, TechniqueCueStyle.Names, FighterStance.Orthodox);

        Assert.That((names[0], names[2]), Is.EqualTo(("Left hook", "Right hook")));
    }

    [Test]
    public void MoveNames_UseTheStanceOfTheRunRatherThanTheSavedOneAndKeepNumbers()
    {
        var drill = Drill("lead-hook", "rear-knee");

        var names = _texts.MoveNames(drill, TechniqueCueStyle.Numbers, FighterStance.Southpaw);

        Assert.That(names, Is.EqualTo(new[] { "3", "Left knee" }));
    }

    [TestCase(FighterStance.Orthodox, false, "Short arc to the head with the left hand.", "Left hook")]
    [TestCase(FighterStance.Southpaw, true, "Short arc to the head with the right hand.", "Right hook")]
    public void PunchGuide_FollowsTheStance(FighterStance stance, bool mirrored, string leadHookDescription, string leadHookName)
    {
        _stances.Handle(new SaveFighterStanceCommand(stance));

        var sut = new PunchGuideViewModel(new PopupCloser(), _texts);

        Assert.Multiple(() =>
        {
            Assert.That((sut.PunchGuide[2].Name, sut.PunchGuide[2].Description), Is.EqualTo((leadHookName, leadHookDescription)));
            Assert.That(sut.PunchGuide.Select(p => p.IsMirrored), Is.All.EqualTo(mirrored));
            Assert.That(sut.PunchGuide[0].ImageScaleX, Is.EqualTo(mirrored ? -1 : 1));
            Assert.That(sut.SideHint, Does.Contain(mirrored ? "left hook" : "right hook"));
        });
    }

    [Test]
    public void StanceChoice_StartsOrthodoxAndSavesThePick()
    {
        var sut = new StanceChoiceViewModel(_stances, Substitute.For<IAppLogger>());
        var before = (sut.IsOrthodox, sut.IsSouthpaw);

        sut.IsSouthpaw = true;

        var reopened = new StanceChoiceViewModel(_stances, Substitute.For<IAppLogger>());
        Assert.That(before, Is.EqualTo((true, false)));
        Assert.That((reopened.IsOrthodox, reopened.IsSouthpaw, sut.HasSaveFailed), Is.EqualTo((false, true, false)));
    }

    [Test]
    public void StanceChoice_WhenSavingFails_ShowsTheStoredStanceAndTheError()
    {
        var settings = Substitute.For<ISettings>();
        settings.GetString(Arg.Any<string>(), Arg.Any<string>()).Returns(call => call.ArgAt<string>(1));
        settings.When(s => s.SetString(Arg.Any<string>(), Arg.Any<string>())).Do(_ => throw new InvalidOperationException("down"));
        var sut = new StanceChoiceViewModel(new FighterStanceService(settings), Substitute.For<IAppLogger>());

        sut.IsSouthpaw = true;

        Assert.That((sut.IsOrthodox, sut.IsSouthpaw, sut.HasSaveFailed), Is.EqualTo((true, false, true)));
    }

    private static DrillPlan Drill(params string[] ids) => new(
        "d", WorkoutObjective.Technique, DrillExecutionMode.IndividualCommands,
        [.. ids.Select(id => new TechniqueCall(id, TechniqueCategory.Punch))], TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(2));

    [GeneratedRegex(@"\b(lead|rear)\b", RegexOptions.IgnoreCase, matchTimeoutMilliseconds: 1000)]
    private static partial Regex LeadOrRear();
}
