using Ccw.Boxing.BoxingTrainer.Primitives.Features.Audio;
using NUnit.Framework;

namespace Ccw.Boxing.BoxingTrainer.Tests.Unit.Features.Audio;

[TestFixture]
public sealed class PureAudioFocusPolicyTests
{
    [TestCase(AudioFocusSignal.Gained, AudioFocusAction.Continue)]
    [TestCase(AudioFocusSignal.LostTransientMayDuck, AudioFocusAction.Continue)]
    [TestCase(AudioFocusSignal.LostTransient, AudioFocusAction.Stop)]
    [TestCase(AudioFocusSignal.Lost, AudioFocusAction.Stop)]
    [TestCase(AudioFocusSignal.InterruptionBegan, AudioFocusAction.Stop)]
    [TestCase(AudioFocusSignal.OutputDisconnected, AudioFocusAction.Stop)]
    public void Decide_FollowsTheTable(AudioFocusSignal signal, AudioFocusAction expected)
        => Assert.That(PureAudioFocusPolicy.Decide(signal), Is.EqualTo(expected));

    [Test]
    public void EverySignal_HasADecisionAndADescription()
    {
        foreach (var signal in Enum.GetValues<AudioFocusSignal>())
        {
            Assert.That(PureAudioFocusPolicy.Describe(signal), Is.Not.Empty, signal.ToString());
            Assert.DoesNotThrow(() => PureAudioFocusPolicy.Decide(signal), signal.ToString());
        }
    }

    [Test]
    public void Undefined_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => PureAudioFocusPolicy.Decide((AudioFocusSignal)99));
        Assert.Throws<ArgumentOutOfRangeException>(() => PureAudioFocusPolicy.Describe((AudioFocusSignal)99));
    }
}
