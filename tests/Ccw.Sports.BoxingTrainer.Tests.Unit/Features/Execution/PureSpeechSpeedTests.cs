using Ccw.Sports.BoxingTrainer.Primitives.Features.Execution;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Execution;

/// <summary>Checks how fast <see cref="PureSpeechSpeed"/> plays workout commands at each pace.</summary>
[TestFixture]
public sealed class PureSpeechSpeedTests
{
    [TestCase(20, 1.3)]
    [TestCase(100, 1.3)]
    [TestCase(120, 1.35)]
    [TestCase(200, 1.55)]
    [TestCase(540, 1.6)]
    [TestCase(int.MaxValue - 7, 1.6)]
    public void CommandSpeed_NeverDropsBelowNormalAndRisesALittleWithFaster(int pace, double expected) =>
        Assert.That(PureSpeechSpeed.Commands(pace), Is.EqualTo(expected));
}
