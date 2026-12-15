using Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Execution;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Execution;

/// <summary>Checks how fast <see cref="PureSpeechSpeed"/> plays workout commands at each pace and voice speed.</summary>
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

    [TestCase(100, 100, 1.3)]
    [TestCase(100, 120, 1.56)]
    [TestCase(100, 150, 1.95)]
    [TestCase(540, 150, 2.0)]
    [TestCase(100, 250, 1.95)]
    [TestCase(100, 20, 1.3)]
    public void VoiceSpeed_MultipliesThePaceSpeedUpToTheLimit(int pace, int voiceSpeed, double expected) =>
        Assert.That(PureSpeechSpeed.Commands(pace, voiceSpeed), Is.EqualTo(expected));

    [Test]
    public void UsualVoiceSpeed_ChangesNothing() =>
        Assert.That(PureSpeechSpeed.Commands(160, PureVoiceSpeed.MinimumPercent), Is.EqualTo(PureSpeechSpeed.Commands(160)));

    [TestCase(0, 100)]
    [TestCase(99, 100)]
    [TestCase(102, 100)]
    [TestCase(103, 105)]
    [TestCase(123, 125)]
    [TestCase(150, 150)]
    [TestCase(999, 150)]
    public void Normalize_ClampsAndSnapsToTheStep(int input, int expected) =>
        Assert.That(PureVoiceSpeed.NormalizePercent(input), Is.EqualTo(expected));
}
