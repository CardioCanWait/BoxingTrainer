using Ccw.Sports.BoxingTrainer.Domain.Generation;
using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Generation;

[TestFixture]
public sealed class GenerationFoundationTests
{
    [Test]
    public void Random_SameSeedSameSequence_DifferentSeedDiffers()
    {
        var a = new GenerationRandom(42);
        var b = new GenerationRandom(42);
        var c = new GenerationRandom(43);

        var left = Enumerable.Range(0, 20).Select(_ => a.NextInt(1000)).ToArray();
        var right = Enumerable.Range(0, 20).Select(_ => b.NextInt(1000)).ToArray();
        var other = Enumerable.Range(0, 20).Select(_ => c.NextInt(1000)).ToArray();

        Assert.That(left, Is.EqualTo(right));
        Assert.That(left, Is.Not.EqualTo(other));
    }

    [Test]
    public void Random_SplitMixIsSpecified_FirstOutputForSeedZeroIsStable()
    {
        // Pins the algorithm: saved seeds must keep producing the same workouts across runtimes.
        Assert.That(new GenerationRandom(0).NextUInt64(), Is.EqualTo(0xE220A8397B1DCDAFUL));
    }

    [Test]
    public void Random_ForkIsIndependentOfParentProgressionOrder_AndDoesNotAdvanceParent()
    {
        var parent = new GenerationRandom(7);
        var first = parent.Fork("drill-1").NextInt(1000000);
        var again = parent.Fork("drill-1").NextInt(1000000);
        var other = parent.Fork("drill-2").NextInt(1000000);

        Assert.That(again, Is.EqualTo(first));
        Assert.That(other, Is.Not.EqualTo(first));
    }

    [Test]
    public void Random_ForkIgnoresHowFarTheParentHasAdvanced()
    {
        var parent = new GenerationRandom(7);
        var before = parent.Fork("round-1").NextUInt64();
        for (var i = 0; i < 25; i++)
        {
            parent.NextUInt64();
        }

        Assert.That(parent.Fork("round-1").NextUInt64(), Is.EqualTo(before));
        Assert.That(parent.Fork("round-1").Fork("drill-1").NextUInt64(), Is.EqualTo(new GenerationRandom(7).Fork("round-1").Fork("drill-1").NextUInt64()));
    }

    [Test]
    public void Random_InclusiveRangeSupportsTheFullIntRange()
    {
        var random = new GenerationRandom(3);
        for (var i = 0; i < 200; i++)
        {
            Assert.That(random.NextInt(int.MinValue, int.MaxValue), Is.InRange(int.MinValue, int.MaxValue));
            Assert.That(random.NextInt(-2, 2), Is.InRange(-2, 2));
        }

        Assert.That(random.NextInt(5, 5), Is.EqualTo(5));
    }

    [Test]
    public void Random_RejectsInvalidRanges()
    {
        var random = new GenerationRandom(1);
        Assert.Throws<DomainValidationException>(() => random.NextInt(0));
        Assert.Throws<DomainValidationException>(() => random.NextInt(5, 4));
    }

    [Test]
    public void WeightedPicker_IgnoresZeroWeights_AndHonoursProportions()
    {
        var random = new GenerationRandom(5);
        var items = new[] { "never", "rare", "common" };
        var counts = new Dictionary<string, int> { ["never"] = 0, ["rare"] = 0, ["common"] = 0 };
        for (var i = 0; i < 4000; i++)
        {
            Assert.That(WeightedPicker.TryPick(random, items, s => s switch { "never" => 0, "rare" => 1, _ => 9 }, out var pick), Is.True);
            counts[pick]++;
        }

        Assert.That(counts["never"], Is.EqualTo(0));
        Assert.That(counts["common"], Is.GreaterThan(counts["rare"] * 4));
    }

    [Test]
    public void WeightedPicker_ReturnsFalseWhenNothingEligible()
    {
        Assert.That(WeightedPicker.TryPick(new GenerationRandom(1), new[] { 1, 2 }, _ => 0, out _), Is.False);
        Assert.That(WeightedPicker.TryPick(new GenerationRandom(1), Array.Empty<int>(), _ => 1, out _), Is.False);
    }

    [Test]
    public void Emphasis_DefaultsToNormal_AndScalesWeights()
    {
        var jab = TechniqueCatalog.Default.Get("jab");
        var profile = EmphasisProfile.Default;
        Assert.That(profile.Get("jab"), Is.EqualTo(TechniqueEmphasis.Normal));

        int Weight(TechniqueEmphasis level) => profile.With("jab", level).WeightPercent(jab);

        Assert.That(Weight(TechniqueEmphasis.Excluded), Is.EqualTo(0));
        Assert.That(Weight(TechniqueEmphasis.Reduced), Is.LessThan(Weight(TechniqueEmphasis.Normal)));
        Assert.That(Weight(TechniqueEmphasis.Boosted), Is.GreaterThan(Weight(TechniqueEmphasis.Normal)));
        Assert.That(Weight(TechniqueEmphasis.Mandatory), Is.GreaterThanOrEqualTo(Weight(TechniqueEmphasis.Boosted)));
    }

    [Test]
    public void Emphasis_ListsMandatoryIdsInOrdinalOrder_AndComparesStructurally()
    {
        var a = EmphasisProfile.Default.With("rear-low-kick", TechniqueEmphasis.Mandatory).With("cross", TechniqueEmphasis.Mandatory).With("lead-hook", TechniqueEmphasis.Excluded);
        var b = EmphasisProfile.Default.With("lead-hook", TechniqueEmphasis.Excluded).With("cross", TechniqueEmphasis.Mandatory).With("rear-low-kick", TechniqueEmphasis.Mandatory);

        Assert.That(a.MandatoryIds, Is.EqualTo(new[] { "cross", "rear-low-kick" }));
        Assert.That(a, Is.EqualTo(b));
        Assert.That(a.GetHashCode(), Is.EqualTo(b.GetHashCode()));
        Assert.That(a.With("cross", TechniqueEmphasis.Normal).MandatoryIds, Is.EqualTo(new[] { "rear-low-kick" }));
        Assert.That(a.IsAllowed("lead-hook"), Is.False);
    }

    [Test]
    public void Options_RejectUnavailableMandatoryTechniqueAndBadIntensity()
    {
        var matrix = TransitionMatrix.Create(TechniqueCatalog.Default, SportRuleset.Boxing, SkillLevel.Beginner);
        var kick = EmphasisProfile.Default.With("rear-low-kick", TechniqueEmphasis.Mandatory);

        Assert.Throws<DomainValidationException>(() => new GenerationOptions(matrix, WorkoutObjective.Technique, 5, 1, kick));
        Assert.Throws<DomainValidationException>(() => new GenerationOptions(matrix, WorkoutObjective.Technique, 11, 1));
    }
}
