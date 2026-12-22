using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Techniques;

[TestFixture]
public sealed class TransitionMatrixTests
{
    private static readonly TechniqueCatalog Catalog = TechniqueCatalog.Default;

    private static TransitionMatrix Matrix(SportRuleset ruleset, SkillLevel level = SkillLevel.Advanced) => TransitionMatrix.Create(Catalog, ruleset, level);

    [Test]
    public void TechniqueCatalog_DoesNotContainRemovedStepForward()
    {
        Assert.That(Catalog.All.Select(technique => technique.Id), Does.Not.Contain("step-forward"));
    }

    public static IEnumerable<TestCaseData> AllMatrices()
    {
        foreach (var ruleset in SportRuleset.All)
        {
            foreach (var level in Enum.GetValues<SkillLevel>())
            {
                yield return new TestCaseData(ruleset, level).SetName($"{ruleset}@{level}");
            }
        }
    }

    [TestCaseSource(nameof(AllMatrices))]
    public void Matrix_AgreesWithTheRulesForEveryPair(SportRuleset ruleset, SkillLevel level)
    {
        var matrix = Matrix(ruleset, level);

        foreach (var from in matrix.Techniques)
        {
            foreach (var to in matrix.Techniques)
            {
                Assert.That(matrix.IsValid(from.Id, to.Id), Is.EqualTo(TransitionRules.Evaluate(from, to).IsValid), $"{from}->{to}");
                Assert.That(matrix.Evaluate(from.Id, to.Id), Is.EqualTo(TransitionRules.Evaluate(from, to)));
            }
        }
    }

    [TestCaseSource(nameof(AllMatrices))]
    public void Matrix_HasNoDeadEndsOrUnreachableTechniques(SportRuleset ruleset, SkillLevel level)
    {
        var matrix = Matrix(ruleset, level);
        var reachable = matrix.Techniques.SelectMany(t => matrix.Successors(t.Id)).Select(t => t.Id).ToHashSet();

        Assert.Multiple(() =>
        {
            Assert.That(matrix.Techniques.Where(t => matrix.Successors(t.Id).IsEmpty).Select(t => t.Id), Is.Empty);
            Assert.That(matrix.Techniques.Select(t => t.Id).Where(id => !reachable.Contains(id)), Is.Empty);
        });
    }

    [TestCaseSource(nameof(AllMatrices))]
    public void Matrix_OnlyContainsLegalTechniquesUpToTheLevel(SportRuleset ruleset, SkillLevel level)
    {
        Assert.That(Matrix(ruleset, level).Techniques, Has.All.Matches<TechniqueDefinition>(t => ruleset.IsLegal(t) && t.MinimumSkill <= level));
    }

    [TestCaseSource(nameof(AllMatrices))]
    public void Matrix_EveryDefenceHasACounterStrikeAndEveryStrikeHasADefenceOrNone(SportRuleset ruleset, SkillLevel level)
    {
        var matrix = Matrix(ruleset, level);

        foreach (var defense in matrix.Techniques.Where(t => t.Category == TechniqueCategory.Defense))
        {
            Assert.That(matrix.CounterStrikes(defense.Id), Is.Not.Empty, defense.Id);
        }
    }

    [Test]
    public void Matrix_IsDeterministic()
    {
        var first = Matrix(SportRuleset.MuayThai);
        var second = Matrix(SportRuleset.MuayThai);

        foreach (var technique in first.Techniques)
        {
            Assert.That(first.Successors(technique.Id).Select(t => t.Id), Is.EqualTo(second.Successors(technique.Id).Select(t => t.Id)));
        }
    }

    [Test]
    public void Boxing_ExcludesKicksAndKnees()
    {
        var matrix = Matrix(SportRuleset.Boxing);

        Assert.Multiple(() =>
        {
            Assert.That(matrix.Contains("jab"), Is.True);
            Assert.That(matrix.Contains("rear-low-kick"), Is.False);
            Assert.That(matrix.IsValid("jab", "rear-low-kick"), Is.False);
            Assert.That(matrix.Techniques, Has.None.Matches<TechniqueDefinition>(t => t.Category is TechniqueCategory.Kick or TechniqueCategory.Knee or TechniqueCategory.Elbow));
        });
    }

    [Test]
    public void BeginnerLevel_ExcludesIntermediateAndAdvancedTechniques()
    {
        var matrix = Matrix(SportRuleset.Boxing, SkillLevel.Beginner);

        Assert.Multiple(() =>
        {
            Assert.That(matrix.Contains("jab"), Is.True);
            Assert.That(matrix.Contains("lead-low-kick"), Is.False);
            Assert.That(matrix.Contains("switch-stance"), Is.False);
        });
    }

    [Test]
    public void Beginner_MayUseEveryPunch()
    {
        var matrix = Matrix(SportRuleset.Boxing, SkillLevel.Beginner);

        Assert.That(Catalog.InCategory(TechniqueCategory.Punch).Where(p => !p.IsLateRoundsOnly).Select(p => p.Id).Where(id => !matrix.Contains(id)), Is.Empty);
    }

    [Test]
    public void Successors_FollowCatalogueOrder()
    {
        var matrix = Matrix(SportRuleset.Boxing);
        var order = Catalog.All.Select(t => t.Id).ToList();
        var ids = matrix.Successors("jab").Select(t => t.Id).ToList();

        Assert.That(ids, Is.EqualTo(ids.OrderBy(order.IndexOf).ToList()));
        Assert.That(ids, Does.Contain("cross").And.Contain("jab").And.Contain("slip"));
        Assert.That(ids, Does.Not.Contain("burpee"));
    }

    [Test]
    public void Defenses_ListsOnlyAnsweringDefencesInTheMatrix()
    {
        var boxing = Matrix(SportRuleset.Boxing).Defenses("jab").Select(d => d.Id).ToList();
        var muayThaiLowKick = Matrix(SportRuleset.MuayThai).Defenses("rear-low-kick").Select(d => d.Id).ToList();

        Assert.Multiple(() =>
        {
            Assert.That(boxing, Does.Contain("slip").And.Contain("parry").And.Contain("block-high"));
            Assert.That(boxing, Does.Not.Contain("check-kick").And.Not.Contain("block-body"));
            Assert.That(muayThaiLowKick, Is.EqualTo(new[] { "check-kick", "evade-low-kick" }));
        });
    }

    [Test]
    public void CounterStrikes_ExcludeNonStrikesAndInvalidFollowUps()
    {
        var matrix = Matrix(SportRuleset.Boxing);
        var counters = matrix.CounterStrikes("slip").Select(t => t.Id).ToList();

        Assert.Multiple(() =>
        {
            Assert.That(counters, Does.Contain("cross").And.Contain("lead-hook"));
            Assert.That(counters, Has.All.Matches<string>(id => matrix.Get(id).IsStrike));
            Assert.Throws<DomainValidationException>(() => matrix.CounterStrikes("jab").ToList());
        });
    }

    [Test]
    public void Lookups_RejectUnavailableTechniquesAndNull()
    {
        var matrix = Matrix(SportRuleset.Boxing);

        Assert.Multiple(() =>
        {
            Assert.Throws<DomainValidationException>(() => matrix.Get("rear-low-kick"));
            Assert.Throws<DomainValidationException>(() => matrix.Successors("nope"));
            Assert.Throws<DomainValidationException>(() => matrix.Get(null!));
            Assert.That(matrix.IsValid(null, "jab"), Is.False);
            Assert.That(matrix.IsValid("jab", "nope"), Is.False);
            Assert.That(matrix.Contains(null), Is.False);
            Assert.Throws<ArgumentNullException>(() => TransitionMatrix.Create(null!, SportRuleset.Boxing));
            Assert.Throws<ArgumentNullException>(() => TransitionMatrix.Create(Catalog, null!));
            Assert.Throws<DomainValidationException>(() => TransitionMatrix.Create(Catalog, SportRuleset.Boxing, (SkillLevel)9));
        });
    }

    [TestCase("leg-swings")]
    [TestCase("hip-flexor-stretch")]
    public void Create_LeavesOutTechniquesOfAuthoredWorkouts(string id)
    {
        var matrix = TransitionMatrix.Create(TechniqueCatalog.Default, SportRuleset.MuayThai, SkillLevel.Advanced);

        Assert.Multiple(() =>
        {
            Assert.That(TechniqueCatalog.Default.Contains(id), Is.True);
            Assert.That(matrix.Contains(id), Is.False);
        });
    }
}
