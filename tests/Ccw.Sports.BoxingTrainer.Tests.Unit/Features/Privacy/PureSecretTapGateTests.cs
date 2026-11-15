using Ccw.Sports.BoxingTrainer.Primitives.Features.Privacy;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Privacy;

/// <summary>Verifies that <see cref="PureSecretTapGate"/> unlocks exactly at the eighth tap and never before.</summary>
[TestFixture]
public sealed class PureSecretTapGateTests
{
    [Test]
    public void Register_DoesNotUnlock_BeforeTheRequiredTapCount()
    {
        var taps = 0;
        for (var i = 1; i < PureSecretTapGate.RequiredTaps; i++)
        {
            taps = PureSecretTapGate.Register(taps, out var unlocked);
            Assert.That(unlocked, Is.False, $"tap {i}");
        }
    }

    [Test]
    public void Register_Unlocks_OnTheEighthTapAndStaysUnlocked()
    {
        var taps = 0;
        var unlocked = false;
        for (var i = 0; i < PureSecretTapGate.RequiredTaps; i++)
        {
            taps = PureSecretTapGate.Register(taps, out unlocked);
        }

        Assert.Multiple(() =>
        {
            Assert.That(PureSecretTapGate.RequiredTaps, Is.EqualTo(8));
            Assert.That(unlocked, Is.True);
            Assert.That(PureSecretTapGate.Register(taps, out var again), Is.EqualTo(PureSecretTapGate.RequiredTaps));
            Assert.That(again, Is.True);
        });
    }
}
