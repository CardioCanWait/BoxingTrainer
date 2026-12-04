using Ccw.Sports.BoxingTrainer.Primitives.Features.Execution;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Execution;

/// <summary>Tests of <see cref="PureSpeechSpeed"/>: how much faster the called moves are spoken at each pace.</summary>
[TestFixture]
public sealed class PureSpeechSpeedTests
{
    [TestCase(35, 1.0)]
    [TestCase(77, 1.0)]
    [TestCase(100, 1.0)]
    [TestCase(130, 1.07)]
    [TestCase(169, 1.14)]
    [TestCase(220, 1.22)]
    [TestCase(286, 1.3)]
    [TestCase(400, 1.3)]
    public void For_IsNormalUpToThePlannedPaceAndRisesInEqualRatios(int pace, double expected) =>
        Assert.That(PureSpeechSpeed.For(pace), Is.EqualTo(expected).Within(0.005));
}
