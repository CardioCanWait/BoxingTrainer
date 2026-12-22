using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Techniques;

[TestFixture]
public sealed class TechniqueCatalogTests
{
    private static readonly TechniqueCatalog Catalog = TechniqueCatalog.Default;

    [Test]
    public void Default_ContainsEveryCategory()
    {
        foreach (var category in Enum.GetValues<TechniqueCategory>())
        {
            Assert.That(Catalog.InCategory(category), Is.Not.Empty, category.ToString());
        }
    }

    [Test]
    public void Default_IdsAndAudioKeysAreUniqueAndConventional()
    {
        Assert.Multiple(() =>
        {
            Assert.That(Catalog.All.Select(d => d.Id).Distinct().Count(), Is.EqualTo(Catalog.All.Length));
            Assert.That(Catalog.All.Select(d => d.AudioKey).Distinct().Count(), Is.EqualTo(Catalog.All.Length));
            Assert.That(Catalog.All, Has.All.Matches<TechniqueDefinition>(d => d.AudioKey == "technique." + d.Id));
            Assert.That(Catalog.All, Has.All.Matches<TechniqueDefinition>(d => d.Id == d.Id.ToLowerInvariant() && !d.Id.Contains(' ')));
        });
    }

    [Test]
    public void Default_IdsDoNotNameAbsoluteSides()
    {
        Assert.That(Catalog.All.Select(d => d.Id), Has.None.Contains("left").And.None.Contains("right"));
    }

    [Test]
    public void Default_StrikesHaveLimbLevelAndRange()
    {
        foreach (var strike in Catalog.All.Where(d => d.IsStrike))
        {
            Assert.Multiple(() =>
            {
                Assert.That(strike.Limb, Is.Not.EqualTo(StanceLimb.None), strike.Id);
                Assert.That(strike.TargetLevel, Is.Not.EqualTo(TargetLevel.None), strike.Id);
                Assert.That(strike.UsesLeg, Is.EqualTo(strike.Category is TechniqueCategory.Kick or TechniqueCategory.Knee), strike.Id);
            });
        }
    }

    [Test]
    public void Default_NonStrikesHaveNoTargetLevel()
    {
        Assert.That(Catalog.All.Where(d => !d.IsStrike), Has.All.Matches<TechniqueDefinition>(d => d.TargetLevel == TargetLevel.None));
    }

    [Test]
    public void Default_CoversTheNamedV1Vocabulary()
    {
        string[] required =
        [
            "jab", "cross", "lead-hook", "rear-hook", "lead-uppercut", "rear-uppercut", "rear-low-kick", "lead-teep",
            "rear-teep", "switch-kick", "lead-knee", "rear-knee", "lead-elbow", "rear-elbow", "slip", "duck", "parry",
            "block-high", "check-kick", "sprawl", "burpee",
        ];

        Assert.That(required.Where(id => !Catalog.Contains(id)), Is.Empty);
    }

    [Test]
    public void Default_ExcludesClinchWork()
    {
        Assert.That(Catalog.All.Select(d => d.Id), Has.None.Contains("clinch"));
    }

    [Test]
    public void Default_OffersBeginnerTechniquesInEveryCategory()
    {
        foreach (var category in new[] { TechniqueCategory.Punch, TechniqueCategory.Kick, TechniqueCategory.Defense, TechniqueCategory.Conditioning })
        {
            Assert.That(Catalog.InCategory(category).Any(d => d.MinimumSkill == SkillLevel.Beginner), Is.True, category.ToString());
        }
    }

    [TestCase("check-kick", SkillLevel.Beginner)]
    [TestCase("evade-low-kick", SkillLevel.Beginner)]
    [TestCase("switch-kick", SkillLevel.Advanced)]
    public void Default_UnlocksKickMovesAtTheirLevel(string id, SkillLevel level) =>
        Assert.That(Catalog.Get(id).MinimumSkill, Is.EqualTo(level));

    [Test]
    public void Default_OnlySwitchKickHasATemporaryStanceEffect()
    {
        Assert.Multiple(() =>
        {
            Assert.That(Catalog.All.Where(d => d.StanceEffect == StanceEffect.Temporary).Select(d => d.Id), Is.EqualTo(new[] { "switch-kick" }));
            Assert.That(Catalog.All, Has.None.Matches<TechniqueDefinition>(d => d.StanceEffect == StanceEffect.Changes));
        });
    }

    [Test]
    public void Default_DefencesAnswerSomeStrikeInTheCatalog()
    {
        foreach (var defense in Catalog.InCategory(TechniqueCategory.Defense))
        {
            Assert.That(Catalog.All.Any(defense.Answers), Is.True, defense.Id);
        }
    }

    [Test]
    public void Get_ReturnsDefinitionAndToCallMatches()
    {
        var jab = Catalog.Get("jab");

        Assert.Multiple(() =>
        {
            Assert.That(jab.Limb, Is.EqualTo(StanceLimb.LeadHand));
            Assert.That(jab.Range, Is.EqualTo(TechniqueRange.Long));
            Assert.That(jab.ToCall(), Is.EqualTo(new TechniqueCall("jab", TechniqueCategory.Punch, StanceLimb.LeadHand, TargetLevel.High)));
        });
    }

    [Test]
    public void Get_UnknownId_Throws()
    {
        Assert.Throws<DomainValidationException>(() => Catalog.Get("flying-armbar"));
        Assert.That(Catalog.TryGet(null, out _), Is.False);
    }

    [Test]
    public void Constructor_RejectsDuplicateIdsAndAudioKeys()
    {
        var jab = Catalog.Get("jab");
        var sameKey = new TechniqueDefinition("jab2", TechniqueCategory.Punch, StanceLimb.LeadHand, TargetLevel.High, TechniqueRange.Long, 10,
            jab.AudioKey, SkillLevel.Beginner, TechniqueCadence.Quick, StanceEffect.None, true, [CombatSport.Boxing]);

        Assert.Throws<DomainValidationException>(() => new TechniqueCatalog([jab, jab]));
        Assert.Throws<DomainValidationException>(() => new TechniqueCatalog([jab, sameKey]));
        Assert.Throws<DomainValidationException>(() => new TechniqueCatalog([]));
        Assert.Throws<DomainValidationException>(() => new TechniqueCatalog(null!));
    }

    [TestCase(0)]
    [TestCase(101)]
    public void Definition_RejectsOutOfRangeWeight(int weight)
    {
        Assert.Throws<DomainValidationException>(() => Strike(weight: weight));
    }

    [Test]
    public void Definition_RejectsInconsistentMetadata()
    {
        Assert.Multiple(() =>
        {
            Assert.Throws<DomainValidationException>(() => Strike(level: TargetLevel.None));
            Assert.Throws<DomainValidationException>(() => Strike(limb: StanceLimb.None));
            Assert.Throws<DomainValidationException>(() => Strike(category: TechniqueCategory.Kick));
            Assert.Throws<DomainValidationException>(() => Strike(audioKey: " "));
            Assert.Throws<DomainValidationException>(() => Strike(sports: []));
            Assert.Throws<DomainValidationException>(() => Strike(effect: StanceEffect.Changes));
            Assert.Throws<DomainValidationException>(() => Strike(cadence: TechniqueCadence.Committed, repeatable: true));
            Assert.Throws<DomainValidationException>(() => Strike(category: (TechniqueCategory)99));
            Assert.Throws<DomainValidationException>(() => Strike(defends: [TechniqueCategory.Punch]));
            Assert.Throws<DomainValidationException>(() => Defense(against: [], levels: [TargetLevel.High]));
            Assert.Throws<DomainValidationException>(() => Defense(against: [TechniqueCategory.Footwork], levels: [TargetLevel.High]));
            Assert.Throws<DomainValidationException>(() => Defense(against: [TechniqueCategory.Punch], levels: [TargetLevel.None]));
            Assert.Throws<DomainValidationException>(() => Defense(against: [(TechniqueCategory)99], levels: [TargetLevel.High]));
            Assert.Throws<DomainValidationException>(() => Defense(against: [TechniqueCategory.Punch], levels: [(TargetLevel)99]));
            Assert.Throws<DomainValidationException>(() => Footwork(StanceLimb.LeadHand));
        });
    }

    [Test]
    public void Answers_RequiresMatchingCategoryAndLevel()
    {
        var parry = Catalog.Get("parry");

        Assert.Multiple(() =>
        {
            Assert.That(parry.Answers(Catalog.Get("jab")), Is.True);
            Assert.That(parry.Answers(Catalog.Get("body-jab")), Is.True);
            Assert.That(parry.Answers(Catalog.Get("rear-low-kick")), Is.False);
            Assert.That(Catalog.Get("jab").Answers(Catalog.Get("cross")), Is.False);
            Assert.That(Catalog.Get("check-kick").Answers(Catalog.Get("rear-low-kick")), Is.True);
            Assert.That(Catalog.Get("check-kick").Answers(Catalog.Get("rear-high-kick")), Is.False);
        });
    }

    private static TechniqueDefinition Strike(
        int weight = 50,
        TargetLevel level = TargetLevel.High,
        StanceLimb limb = StanceLimb.LeadHand,
        TechniqueCategory category = TechniqueCategory.Punch,
        string audioKey = "technique.test",
        CombatSport[]? sports = null,
        StanceEffect effect = StanceEffect.None,
        TechniqueCategory[]? defends = null,
        TechniqueCadence cadence = TechniqueCadence.Quick,
        bool repeatable = true) =>
        new("test", category, limb, level, TechniqueRange.Long, weight, audioKey, SkillLevel.Beginner, cadence, effect, repeatable,
            sports ?? [CombatSport.Boxing], defends);

    [TestCase(TechniqueCategory.WarmUp)]
    [TestCase(TechniqueCategory.CoolDown)]
    public void Constructor_RejectsADefenceAgainstAnExercise(TechniqueCategory category)
    {
        Assert.Throws<DomainValidationException>(() => Defense([category], [TargetLevel.High]));
    }

    private static TechniqueDefinition Footwork(StanceLimb limb) =>
        new("test", TechniqueCategory.Footwork, limb, TargetLevel.None, TechniqueRange.Mid, 10, "technique.test", SkillLevel.Beginner,
            TechniqueCadence.Quick, StanceEffect.None, true, [CombatSport.Boxing]);

    private static TechniqueDefinition Defense(TechniqueCategory[] against, TargetLevel[] levels) =>
        new("test", TechniqueCategory.Defense, StanceLimb.None, TargetLevel.None, TechniqueRange.Mid, 10, "technique.test", SkillLevel.Beginner,
            TechniqueCadence.Quick, StanceEffect.None, true, [CombatSport.Boxing], against, levels);
}
