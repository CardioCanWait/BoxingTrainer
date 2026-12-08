using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Techniques;

[TestFixture]
public sealed class SportRulesetTests
{
    private static readonly TechniqueCatalog Catalog = TechniqueCatalog.Default;

    private static IReadOnlyList<string> Legal(SportRuleset ruleset) => ruleset.LegalTechniques(Catalog).Select(d => d.Id).ToList();

    private static IEnumerable<TechniqueCategory> Categories(SportRuleset ruleset) => ruleset.LegalTechniques(Catalog).Select(d => d.Category).Distinct();

    [Test]
    public void Boxing_AllowsOnlyPunchesDefenceFootworkConditioningAndWarmUp()
    {
        Assert.Multiple(() =>
        {
            Assert.That(Categories(SportRuleset.Boxing), Is.EquivalentTo(new[]
            {
                TechniqueCategory.Punch, TechniqueCategory.Defense, TechniqueCategory.Footwork, TechniqueCategory.Conditioning, TechniqueCategory.WarmUp,
                TechniqueCategory.CoolDown,
            }));
            Assert.That(Legal(SportRuleset.Boxing), Does.Contain("jab").And.Contain("slip").And.Not.Contain("rear-low-kick").And.Not.Contain("check-kick"));
        });
    }

    [Test]
    public void KickboxingK1_AllowsKicksIncludingLowAndKneesButNoElbows()
    {
        var legal = Legal(SportRuleset.KickboxingK1);

        Assert.Multiple(() =>
        {
            Assert.That(legal, Does.Contain("rear-low-kick").And.Contain("lead-teep").And.Contain("switch-kick").And.Contain("rear-knee").And.Contain("check-kick"));
            Assert.That(legal, Has.None.Contains("elbow"));
        });
    }

    [Test]
    public void KickboxingFullContact_ForbidsLowKicksKneesAndElbows()
    {
        var legal = Legal(SportRuleset.KickboxingFullContact);

        Assert.Multiple(() =>
        {
            Assert.That(legal, Does.Contain("rear-middle-kick").And.Contain("rear-high-kick").And.Contain("lead-teep"));
            Assert.That(legal, Has.None.Contains("low-kick").And.None.EqualTo("lead-knee").And.None.EqualTo("rear-knee").And.None.Contains("elbow"));
            Assert.That(legal, Does.Not.Contain("evade-low-kick"));
        });
    }

    [Test]
    public void KickboxingRulesets_DoNotShareTheSamePermittedTechniques()
    {
        Assert.That(Legal(SportRuleset.KickboxingK1), Is.Not.EquivalentTo(Legal(SportRuleset.KickboxingFullContact)));
    }

    [Test]
    public void MuayThai_AllowsEveryCategoryIncludingKneesAndElbows()
    {
        Assert.Multiple(() =>
        {
            Assert.That(Categories(SportRuleset.MuayThai), Is.EquivalentTo(Enum.GetValues<TechniqueCategory>()));
            Assert.That(Legal(SportRuleset.MuayThai), Is.EquivalentTo(Catalog.All.Select(d => d.Id)));
        });
    }

    [Test]
    public void EveryRuleset_AllowsAtLeastOneBeginnerStrikeAndDefence()
    {
        foreach (var ruleset in SportRuleset.All)
        {
            var legal = ruleset.LegalTechniques(Catalog).ToList();
            Assert.Multiple(() =>
            {
                Assert.That(legal.Any(d => d.IsStrike && d.MinimumSkill == SkillLevel.Beginner), Is.True, ruleset.ToString());
                Assert.That(legal.Any(d => d.Category == TechniqueCategory.Defense && d.MinimumSkill == SkillLevel.Beginner), Is.True, ruleset.ToString());
            });
        }
    }

    [Test]
    public void Vocabulary_IsStrictlyGrowingFromBoxingToMuayThai()
    {
        Assert.Multiple(() =>
        {
            Assert.That(Legal(SportRuleset.Boxing), Is.SubsetOf(Legal(SportRuleset.KickboxingFullContact)));
            Assert.That(Legal(SportRuleset.KickboxingFullContact), Is.SubsetOf(Legal(SportRuleset.KickboxingK1)));
            Assert.That(Legal(SportRuleset.KickboxingK1), Is.SubsetOf(Legal(SportRuleset.MuayThai)));
            Assert.That(Legal(SportRuleset.Boxing).Count, Is.LessThan(Legal(SportRuleset.KickboxingFullContact).Count));
        });
    }

    [Test]
    public void Find_ResolvesBySportAndId()
    {
        Assert.Multiple(() =>
        {
            Assert.That(SportRuleset.Find(CombatSport.Kickboxing, "k-1"), Is.SameAs(SportRuleset.KickboxingK1));
            Assert.That(SportRuleset.Find(CombatSport.Boxing, "standard"), Is.SameAs(SportRuleset.Boxing));
            Assert.That(SportRuleset.Find(CombatSport.Boxing, "k-1"), Is.Null);
            Assert.That(SportRuleset.Find(CombatSport.MuayThai, null), Is.Null);
            Assert.That(SportRuleset.DefaultFor(CombatSport.Kickboxing), Is.SameAs(SportRuleset.KickboxingK1));
        });
    }

    [Test]
    public void BuiltInRulesets_HaveUniqueSportAndIdPairs()
    {
        Assert.That(SportRuleset.All.Select(r => (r.Sport, r.Id)).Distinct().Count(), Is.EqualTo(SportRuleset.All.Length));
    }

    [Test]
    public void IsLegal_RequiresSportVocabularyMembership()
    {
        var elbowOnlyForThai = Catalog.Get("lead-elbow");
        var permissive = new SportRuleset(CombatSport.Boxing, "custom", Enum.GetValues<TechniqueCategory>(), allowsLowKicks: true);

        Assert.Multiple(() =>
        {
            Assert.That(permissive.IsLegal(elbowOnlyForThai), Is.False);
            Assert.That(permissive.IsLegal(Catalog.Get("rear-low-kick")), Is.False);
            Assert.That(permissive.IsLegal(Catalog.Get("jab")), Is.True);
        });
    }

    [Test]
    public void Constructor_ValidatesInput()
    {
        Assert.Multiple(() =>
        {
            Assert.Throws<DomainValidationException>(() => new SportRuleset(CombatSport.Boxing, " ", [TechniqueCategory.Punch], true));
            Assert.Throws<DomainValidationException>(() => new SportRuleset(CombatSport.Boxing, "x", [], true));
            Assert.Throws<DomainValidationException>(() => new SportRuleset(CombatSport.Boxing, "x", null!, true));
            Assert.Throws<DomainValidationException>(() => new SportRuleset((CombatSport)9, "x", [TechniqueCategory.Punch], true));
            Assert.Throws<DomainValidationException>(() => new SportRuleset(CombatSport.Boxing, "x", [(TechniqueCategory)99], true));
            Assert.Throws<ArgumentNullException>(() => SportRuleset.Boxing.IsLegal(null!));
            Assert.Throws<ArgumentNullException>(() => SportRuleset.Boxing.LegalTechniques(null!));
        });
    }
}
