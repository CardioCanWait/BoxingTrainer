using Ccw.Sports.BoxingTrainer.Domain.Generation;
using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Generation;

[TestFixture]
public sealed class CombinationGeneratorTests
{
    private static readonly TechniqueCatalog Catalog = TechniqueCatalog.Default;

    public static IEnumerable<TestCaseData> Scenarios()
    {
        foreach (var ruleset in SportRuleset.All)
        {
            foreach (var skill in Enum.GetValues<SkillLevel>())
            {
                foreach (var objective in Enum.GetValues<WorkoutObjective>())
                {
                    yield return new TestCaseData(ruleset, skill, objective).SetName($"{ruleset}@{skill}/{objective}");
                }
            }
        }
    }

    internal static GenerationOptions Options(SportRuleset ruleset, SkillLevel skill, WorkoutObjective objective, int seed = 1, EmphasisProfile? emphasis = null) =>
        new(TransitionMatrix.Create(Catalog, ruleset, skill), objective, 5, seed, emphasis);

    [TestCaseSource(nameof(Scenarios))]
    public void Combinations_AreValidSequencesWithinLengthAndStanceContinuity(SportRuleset ruleset, SkillLevel skill, WorkoutObjective objective)
    {
        for (var seed = 0; seed < 40; seed++)
        {
            var options = Options(ruleset, skill, objective, seed);
            var request = CombinationRequest.Default(options, loopable: seed % 2 == 0);
            var combination = new CombinationGenerator(options).Generate(request, options.CreateRandom("c"));
            var result = new SequenceValidator(options.Matrix).Validate(combination.Ids, Catalog);

            Assert.Multiple(() =>
            {
                Assert.That(result.IsValid, Is.True, string.Join(">", combination.Ids));
                Assert.That(result.FinalOrientation, Is.EqualTo(StanceOrientation.Original));
                Assert.That(combination.Techniques.Length, Is.InRange(request.MinLength, request.MaxLength), combination.PatternName);
                Assert.That(combination.Techniques.Any(t => t.Category == TechniqueCategory.Conditioning), Is.False);
                if (request.Loopable)
                {
                    Assert.That(options.Matrix.IsValid(combination.Techniques[^1].Id, combination.Techniques[0].Id), Is.True, string.Join(">", combination.Ids));
                }
            });
        }
    }

    [Test]
    public void SameSeedAndOptions_GiveIdenticalCombinations_DifferentSeedsVary()
    {
        string Run(int seed)
        {
            var options = Options(SportRuleset.MuayThai, SkillLevel.Advanced, WorkoutObjective.FightOriented, seed);
            var generator = new CombinationGenerator(options);
            var random = options.CreateRandom("drill");
            return string.Join("|", Enumerable.Range(0, 10).Select(_ => string.Join(">", generator.Generate(CombinationRequest.Default(options, false), random).Ids)));
        }

        Assert.That(Run(11), Is.EqualTo(Run(11)));
        Assert.That(Enumerable.Range(0, 8).Select(Run).Distinct().Count(), Is.GreaterThan(5));
    }

    [Test]
    public void ExcludedTechniques_NeverAppear()
    {
        var emphasis = EmphasisProfile.Default.With("cross", TechniqueEmphasis.Excluded).With("lead-hook", TechniqueEmphasis.Excluded);
        for (var seed = 0; seed < 60; seed++)
        {
            var options = Options(SportRuleset.Boxing, SkillLevel.Intermediate, WorkoutObjective.Technique, seed, emphasis);
            var combination = new CombinationGenerator(options).Generate(CombinationRequest.Default(options, true), options.CreateRandom("x"));
            Assert.That(combination.Ids, Does.Not.Contain("cross").And.Not.Contain("lead-hook"));
        }
    }

    [Test]
    public void BoostedTechniques_AppearMoreOftenThanReducedOnes()
    {
        var emphasis = EmphasisProfile.Default.With("lead-hook", TechniqueEmphasis.Boosted).With("rear-hook", TechniqueEmphasis.Reduced);
        int hooks = 0, rearHooks = 0;
        for (var seed = 0; seed < 300; seed++)
        {
            var options = Options(SportRuleset.Boxing, SkillLevel.Intermediate, WorkoutObjective.Technique, seed, emphasis);
            var ids = new CombinationGenerator(options).Generate(CombinationRequest.Default(options, false), options.CreateRandom("w")).Ids.ToList();
            hooks += ids.Count(i => i == "lead-hook");
            rearHooks += ids.Count(i => i == "rear-hook");
        }

        Assert.That(hooks, Is.GreaterThan(rearHooks * 2));
    }

    [Test]
    public void RequiredTechniques_AreIncluded_AcrossAllRulesets()
    {
        foreach (var ruleset in SportRuleset.All)
        {
            var options = Options(ruleset, SkillLevel.Advanced, WorkoutObjective.Coordination, 3);
            foreach (var required in options.Matrix.Techniques.Where(t => t.Category != TechniqueCategory.Conditioning))
            {
                for (var seed = 0; seed < 3; seed++)
                {
                    var seeded = options.WithSeed(seed);
                    var combination = new CombinationGenerator(seeded).Generate(CombinationRequest.Default(seeded, false, [required]), seeded.CreateRandom("r"));
                    var result = new SequenceValidator(seeded.Matrix).Validate(combination.Ids, Catalog);

                    Assert.That(combination.Ids, Does.Contain(required.Id), $"{ruleset} {required.Id}");
                    Assert.That(result.IsValid, Is.True, $"{required.Id}: {string.Join(">", combination.Ids)}");
                }
            }
        }
    }

    [Test]
    public void StanceChangingRequirement_IsPairedSoTheCombinationEndsInTheStartingStance()
    {
        var options = Options(SportRuleset.Boxing, SkillLevel.Advanced, WorkoutObjective.Coordination, 2);
        var stance = options.Matrix.Techniques.First(t => t.StanceEffect == StanceEffect.Changes);
        var combination = new CombinationGenerator(options).Generate(CombinationRequest.Default(options, true, [stance]), options.CreateRandom("s"));

        Assert.That(combination.Ids.Count(i => i == stance.Id) % 2, Is.EqualTo(0));
        Assert.That(new SequenceValidator(options.Matrix).Validate(combination.Ids, Catalog).FinalOrientation, Is.EqualTo(StanceOrientation.Original));
    }

    [Test]
    public void RecoveryCap_LimitsConsecutiveCommittedTechniques()
    {
        foreach (var skill in Enum.GetValues<SkillLevel>())
        {
            var cap = skill == SkillLevel.Advanced ? 3 : 2;
            for (var seed = 0; seed < 80; seed++)
            {
                var options = Options(SportRuleset.MuayThai, skill, WorkoutObjective.Power, seed);
                var combination = new CombinationGenerator(options).Generate(new CombinationRequest(4, 7, false), options.CreateRandom("p"));
                var run = 0;
                foreach (var t in combination.Techniques)
                {
                    run = t.Cadence == TechniqueCadence.Committed ? run + 1 : 0;
                    Assert.That(run, Is.LessThanOrEqualTo(cap), string.Join(">", combination.Ids));
                }
            }
        }
    }

    [Test]
    public void Patterns_ContainNoTechniqueIds_AndEveryPatternIsUsable()
    {
        var used = new HashSet<string>();
        for (var seed = 0; seed < 400; seed++)
        {
            var options = Options(SportRuleset.MuayThai, SkillLevel.Advanced, Enum.GetValues<WorkoutObjective>()[seed % 8], seed);
            used.Add(new CombinationGenerator(options).Generate(CombinationRequest.Default(options, false), options.CreateRandom("u")).PatternName);
        }

        Assert.That(used, Is.SupersetOf(CombinationGrammar.Patterns.Select(p => p.Name)));
        Assert.That(used, Does.Not.Contain("free-walk"));
    }

    [Test]
    public void RequiredTechniqueExcludedByEmphasis_IsRejected()
    {
        var emphasis = EmphasisProfile.Default.With("cross", TechniqueEmphasis.Excluded);
        var options = Options(SportRuleset.Boxing, SkillLevel.Beginner, WorkoutObjective.Technique, 1, emphasis);
        var cross = Catalog.Get("cross");

        Assert.Throws<DomainValidationException>(() => new CombinationGenerator(options).Generate(new CombinationRequest(2, 4, false, [cross]), options.CreateRandom("e")));
    }

    [Test]
    public void FreeSlotSearch_HonoursLengthLoopAndRecoveryWhenPatternsCannotFit()
    {
        // Min length 9 exceeds every pattern's maximum, forcing the unrestricted search.
        var options = Options(SportRuleset.MuayThai, SkillLevel.Advanced, WorkoutObjective.Power, 4);
        var combination = new CombinationGenerator(options).Generate(new CombinationRequest(9, 10, true), options.CreateRandom("f"));
        var run = 0;
        foreach (var t in combination.Techniques)
        {
            run = t.Cadence == TechniqueCadence.Committed ? run + 1 : 0;
            Assert.That(run, Is.LessThanOrEqualTo(3));
        }

        Assert.Multiple(() =>
        {
            Assert.That(combination.PatternName, Is.EqualTo("free-walk"));
            Assert.That(combination.Techniques.Length, Is.InRange(9, 10));
            Assert.That(new SequenceValidator(options.Matrix).Validate(combination.Ids, Catalog).IsValid, Is.True);
            Assert.That(options.Matrix.IsValid(combination.Techniques[^1].Id, combination.Techniques[0].Id), Is.True);
        });
    }

    [Test]
    public void RequiredTechniqueThatCannotFit_IsRejected()
    {
        var options = Options(SportRuleset.Boxing, SkillLevel.Beginner, WorkoutObjective.Technique);
        var many = options.Matrix.Techniques.Where(t => t.Category != TechniqueCategory.Conditioning).Take(6).ToList();
        Assert.Throws<DomainValidationException>(() => new CombinationGenerator(options).Generate(new CombinationRequest(2, 4, false, many), options.CreateRandom("e")));
    }
}
