using Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Audio;

/// <summary>Covers how the extra time a player takes per recording is measured and summed up into the value speech estimates allow for.</summary>
[TestFixture]
public sealed class PureClipDelayTests
{
    private static TimeSpan Ms(int ms) => TimeSpan.FromMilliseconds(ms);

    [TestCase(770, 400, 370)]
    [TestCase(300, 400, 0)]
    [TestCase(10_000, 400, 1500)]
    public void Sample_IsTheTimeBeyondTheRecordedLength_WithinItsLimits(int takenMs, int recordedMs, int expectedMs) =>
        Assert.That(PureClipDelay.Sample(Ms(takenMs), Ms(recordedMs)), Is.EqualTo(Ms(expectedMs)));

    [Test]
    public void Typical_WithFewerThanThreeSamples_IsTheAssumedDelay() =>
        Assert.That(PureClipDelay.Typical([Ms(900), Ms(900)]), Is.EqualTo(Ms(350)));

    [Test]
    public void Typical_IsTheMiddleSample_SoOneSlowRecordingDoesNotMoveIt() =>
        Assert.That(PureClipDelay.Typical([Ms(300), Ms(1500), Ms(320)]), Is.EqualTo(Ms(320)));

    [Test]
    public void Typical_OfAnEvenCount_IsHalfwayBetweenTheTwoMiddleSamples() =>
        Assert.That(PureClipDelay.Typical([Ms(400), Ms(100), Ms(300), Ms(200)]), Is.EqualTo(Ms(250)));
}
