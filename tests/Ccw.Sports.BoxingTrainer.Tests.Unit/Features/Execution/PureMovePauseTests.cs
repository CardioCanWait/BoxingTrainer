using Ccw.Sports.BoxingTrainer.Domain.Audio;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Execution;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Execution;

[TestFixture]
public sealed class PureMovePauseTests
{
    private static TimeSpan Ms(int ms) => TimeSpan.FromMilliseconds(ms);

    [TestCase(450, 100, 690)]
    [TestCase(450, 125, 552)]
    [TestCase(450, 244, 283)]
    [TestCase(450, 41, 1683)]
    [TestCase(250, 100, 490)]
    [TestCase(120, 244, 148)]
    [TestCase(0, 41, 0)]
    public void Heard_FollowsThePace(int plannedMs, int pace, int expectedMs) =>
        Assert.That(PureMovePause.Heard(Ms(plannedMs), pace), Is.EqualTo(Ms(expectedMs)));

    [TestCase(690, 520)]
    [TestCase(170, 0)]
    [TestCase(0, 0)]
    public void Wait_LeavesOutTheSilenceTheRecordingsAndThePlayerAlreadyAdd(int heardMs, int expectedMs)
    {
        var before = new AudioFragmentTiming(Ms(400), Ms(30), Ms(80));
        var after = new AudioFragmentTiming(Ms(500), Ms(30), Ms(80));

        Assert.That(PureMovePause.Wait(Ms(heardMs), before, after), Is.EqualTo(Ms(expectedMs)));
    }
}
