using Ccw.Sports.BoxingTrainer.Domain.Audio;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Execution;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Execution;

[TestFixture]
public sealed class PureMovePauseTests
{
    private static TimeSpan Ms(int ms) => TimeSpan.FromMilliseconds(ms);

    [TestCase(450, 100, 690)]
    [TestCase(450, 130, 531)]
    [TestCase(450, 286, 241)]
    [TestCase(450, 35, 1971)]
    [TestCase(250, 100, 490)]
    [TestCase(120, 286, 126)]
    [TestCase(0, 35, 0)]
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
