using Ccw.Sports.BoxingTrainer.Domain.Audio;
using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Audio;

/// <summary>The warm-up explanation is told in one fixed order and does not change with stance.</summary>
[TestFixture]
public sealed class PureWarmUpExplanationTests
{
    private static string[] Names(FighterStance stance) => [.. PureWarmUpExplanation.Parts(stance).Select(k => k.Value)];

    [Test]
    public void Parts_AreToldInAFixedOrder() =>
        Assert.That(Names(FighterStance.Orthodox), Is.EqualTo(new[]
        {
            "transition.explain-calls", "transition.explain-where", "transition.explain-moving", "transition.explain-head",
            "transition.explain-numbers", "transition.explain-sides", "transition.explain-left-handed", "transition.explain-focus",
            "transition.explain-technique", "transition.explain-pace",
        }));

    [Test]
    public void Parts_AreTheSameForBothStances() =>
        Assert.That(Names(FighterStance.Southpaw), Is.EqualTo(Names(FighterStance.Orthodox)));

    [Test]
    public void AllKeys_AreEveryPartAndTheEndingCall()
    {
        var expected = PureWarmUpExplanation.Parts(FighterStance.Orthodox).Append(PureWarmUpExplanation.AlmostThere);

        Assert.That(PureWarmUpExplanation.AllKeys(), Is.EquivalentTo(expected));
        Assert.That(PureWarmUpExplanation.AlmostThere.Value, Is.EqualTo("transition.almost-there"));
    }
}
