using Ccw.Sports.BoxingTrainer.Domain.Audio;
using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Audio;

/// <summary>The warm-up explanation is told in one fixed order; only the part about naming a side depends on the stance.</summary>
[TestFixture]
public sealed class PureWarmUpExplanationTests
{
    private static string[] Names(FighterStance stance) => [.. PureWarmUpExplanation.Parts(stance).Select(k => k.Value)];

    [Test]
    public void Parts_AreToldInAFixedOrder() =>
        Assert.That(Names(FighterStance.Orthodox), Is.EqualTo(new[]
        {
            "transition.explain-calls", "transition.explain-where", "transition.explain-moving", "transition.explain-head",
            "transition.explain-numbers-straight", "transition.explain-numbers-hooks", "transition.explain-numbers-uppercuts",
            "transition.explain-sides", "transition.explain-same-side-orthodox", "transition.explain-focus",
            "transition.explain-technique", "transition.explain-pace",
        }));

    [Test]
    public void Parts_ForASouthpaw_DifferOnlyInTheSameSideExample() =>
        Assert.That(Names(FighterStance.Southpaw),
            Is.EqualTo(Names(FighterStance.Orthodox).Select(n => n.Replace("same-side-orthodox", "same-side-southpaw", StringComparison.Ordinal))));

    [Test]
    public void AllKeys_AreEveryPartOfBothStancesAndTheEndingCall()
    {
        var expected = PureWarmUpExplanation.Parts(FighterStance.Orthodox).Concat(PureWarmUpExplanation.Parts(FighterStance.Southpaw))
            .Append(PureWarmUpExplanation.AlmostThere).Distinct();

        Assert.That(PureWarmUpExplanation.AllKeys(), Is.EquivalentTo(expected));
        Assert.That(PureWarmUpExplanation.AlmostThere.Value, Is.EqualTo("transition.almost-there"));
    }
}
