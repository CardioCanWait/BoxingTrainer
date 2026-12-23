using Ccw.Foundation.Logging.Abstractions;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Maui.Features.TrainingSetup.ViewModels;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Execution;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Support;
using NSubstitute;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.TrainingSetup;

/// <summary>Tests the silence after a called combination: its calculation, its saved settings and their sliders.</summary>
[TestFixture]
public sealed class CallPauseTests
{
    private static readonly CallPause Pause = new(1000, 300);

    [TestCase(1, 100, 1000)]
    [TestCase(2, 100, 1300)]
    [TestCase(6, 100, 2500)]
    [TestCase(2, 50, 2600)]
    [TestCase(1, 200, 500)]
    [TestCase(7, 20, 6000)]
    public void Wait_GrowsWithEveryStrikeFollowsThePaceAndIsCapped(int strikes, int pace, int milliseconds) =>
        Assert.That(Pause.Wait(strikes, TimeSpan.FromSeconds(10), pace, WorkoutObjective.Technique),
            Is.EqualTo(TimeSpan.FromMilliseconds(milliseconds)));

    [Test]
    public void Wait_OfAPowerCallKeepsItsPlannedTimeToPerform()
    {
        var planned = TimeSpan.FromSeconds(5 * Domain.Generation.CallTiming.NominalSpeedUp);
        Assert.That(Pause.Wait(3, planned, 100, WorkoutObjective.SpeedAndPower), Is.EqualTo(TimeSpan.FromSeconds(5)));
    }

    [Test]
    public void Service_StartsWithTheDefaultsAndStoresSnappedValues()
    {
        var service = new CallPauseService(new InMemorySettings());
        Assert.That(service.Handle(new GetCallPauseQuery()), Is.EqualTo(new CallPause(1000, 300)));

        Assert.Multiple(() =>
        {
            Assert.That(service.Handle(new SaveCallPauseBaseCommand(1340)), Is.EqualTo(1300));
            Assert.That(service.Handle(new SaveCallPausePerStrikeCommand(4000)), Is.EqualTo(1000));
            Assert.That(service.Handle(new GetCallPauseQuery()), Is.EqualTo(new CallPause(1300, 1000)));
        });
    }

    [Test]
    public void Sliders_SaveTheChosenPauses()
    {
        var service = new CallPauseService(new InMemorySettings());
        var baseline = new CallPauseBaseViewModel(service, Substitute.For<IAppLogger>());
        var perStrike = new CallPausePerStrikeViewModel(service, Substitute.For<IAppLogger>());

        baseline.SliderPosition = 800;
        perStrike.SliderPosition = 420;

        Assert.Multiple(() =>
        {
            Assert.That(baseline.BaseMilliseconds, Is.EqualTo(800));
            Assert.That(perStrike.PerStrikeMilliseconds, Is.EqualTo(400));
            Assert.That(service.Handle(new GetCallPauseQuery()), Is.EqualTo(new CallPause(800, 400)));
        });
    }
}
