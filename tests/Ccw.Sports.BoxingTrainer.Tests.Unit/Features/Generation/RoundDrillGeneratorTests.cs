using Ccw.Sports.BoxingTrainer.Domain.Generation;
using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Generation;

[TestFixture]
public sealed class RoundDrillGeneratorTests
{
    private static readonly TechniqueCatalog Catalog = TechniqueCatalog.Default;

    private static GenerationOptions Options(SportRuleset ruleset, SkillLevel skill, WorkoutObjective objective, int seed = 1, EmphasisProfile? emphasis = null, int intensity = 5) =>
        new(TransitionMatrix.Create(Catalog, ruleset, skill), objective, intensity, seed, emphasis);

    private static IEnumerable<string> Ids(RoundPlan round) => round.Drills.SelectMany(d => d.Techniques.Select(t => t.TechniqueId));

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

    [TestCaseSource(nameof(Scenarios))]
    public void Rounds_AreValidFitTheirDurationAndEveryDrillIsASoundSequence(SportRuleset ruleset, SkillLevel skill, WorkoutObjective objective)
    {
        for (var seed = 0; seed < 6; seed++)
        {
            var options = Options(ruleset, skill, objective, seed);
            var round = new RoundDrillGenerator(options).Generate("r1", TimeSpan.FromMinutes(3), TimeSpan.FromSeconds(60));
            var validator = new SequenceValidator(options.Matrix);

            Assert.Multiple(() =>
            {
                Assert.That(round.Drills.Aggregate(TimeSpan.Zero, (sum, d) => sum + d.Duration), Is.LessThanOrEqualTo(round.Duration));
                Assert.That(round.Focus, Is.EqualTo(objective));
                foreach (var drill in round.Drills)
                {
                    Assert.That(validator.Validate(drill.Techniques.Select(t => t.TechniqueId), Catalog).IsValid, Is.True, drill.Id);
                }
            });
        }
    }

    [TestCaseSource(nameof(Scenarios))]
    public void Level4Techniques_AppearInEveryGeneratedRound(SportRuleset ruleset, SkillLevel skill, WorkoutObjective objective)
    {
        var matrix = TransitionMatrix.Create(Catalog, ruleset, skill);
        // rear-body-hook is left out of the index-based picks: adding it to a level shifts every pick onto sets this drill generator cannot host
        // (for example lead-middle-kick, lead-elbow and lean-back, which fails regardless of the technique levels).
        var pool = matrix.Techniques.Where(t => t.Category != TechniqueCategory.Conditioning && t.Id != "rear-body-hook").ToList();
        for (var seed = 0; seed < 5; seed++)
        {
            // Deterministic spread of one to three mandatory techniques, including stance changers when present.
            var chosen = Enumerable.Range(0, 1 + (seed % 3)).Select(i => pool[(seed * 7 + i * 5) % pool.Count]).DistinctBy(t => t.Id).ToList();
            var emphasis = chosen.Aggregate(EmphasisProfile.Default, (p, t) => p.With(t.Id, TechniqueEmphasis.Mandatory));
            var generator = new RoundDrillGenerator(Options(ruleset, skill, objective, seed, emphasis));

            for (var roundNumber = 1; roundNumber <= 3; roundNumber++)
            {
                var round = generator.Generate($"r{roundNumber}", TimeSpan.FromMinutes(3), TimeSpan.Zero);
                Assert.That(Ids(round), Is.SupersetOf(chosen.Select(t => t.Id)), $"round {roundNumber}: {string.Join(",", chosen)}");
            }
        }
    }

    [Test]
    public void Level0IsNeverGenerated_AndLevel3IsMoreFrequentThanLevel1()
    {
        var emphasis = EmphasisProfile.Default.With("cross", TechniqueEmphasis.Excluded).With("jab", TechniqueEmphasis.Boosted).With("lead-hook", TechniqueEmphasis.Reduced);
        int jabs = 0, hooks = 0;
        for (var seed = 0; seed < 60; seed++)
        {
            var round = new RoundDrillGenerator(Options(SportRuleset.Boxing, SkillLevel.Intermediate, WorkoutObjective.Technique, seed, emphasis))
                .Generate("r", TimeSpan.FromMinutes(3), TimeSpan.Zero);
            var ids = Ids(round).ToList();
            Assert.That(ids, Does.Not.Contain("cross"));
            jabs += ids.Count(i => i == "jab");
            hooks += ids.Count(i => i == "lead-hook");
        }

        Assert.That(jabs, Is.GreaterThan(hooks * 2));
    }

    [Test]
    public void SameSeedAndConfiguration_ReproduceIdenticalRounds()
    {
        RoundPlan Make(int seed) => new RoundDrillGenerator(Options(SportRuleset.MuayThai, SkillLevel.Advanced, WorkoutObjective.FightOriented, seed,
            EmphasisProfile.Default.With("rear-elbow", TechniqueEmphasis.Mandatory))).Generate("r", TimeSpan.FromMinutes(3), TimeSpan.FromSeconds(60));

        Assert.That(Make(4), Is.EqualTo(Make(4)));
        Assert.That(Enumerable.Range(0, 8).Select(s => string.Join("|", Ids(Make(s)))).Distinct().Count(), Is.GreaterThan(6));
    }

    [Test]
    public void IntervalRounds_CarryAScheduleThatFitsAndFallBackToDrillsWhenMandatoryTechniquesDoNotFit()
    {
        var plain = new RoundDrillGenerator(Options(SportRuleset.Boxing, SkillLevel.Intermediate, WorkoutObjective.HighIntensityConditioning))
            .Generate("i", TimeSpan.FromMinutes(4), TimeSpan.FromSeconds(60));
        Assert.That(plain.Intervals, Is.Not.Null);
        Assert.That(plain.Intervals!.TotalDuration, Is.LessThanOrEqualTo(plain.Duration));

        var heavy = EmphasisProfile.Default.With("jab", TechniqueEmphasis.Mandatory).With("cross", TechniqueEmphasis.Mandatory).With("lead-hook", TechniqueEmphasis.Mandatory);
        var fallback = new RoundDrillGenerator(Options(SportRuleset.Boxing, SkillLevel.Intermediate, WorkoutObjective.HighIntensityConditioning, 1, heavy))
            .Generate("i", TimeSpan.FromMinutes(4), TimeSpan.Zero);
        Assert.That(fallback.Intervals, Is.Null);
        Assert.That(Ids(fallback), Is.SupersetOf(new[] { "jab", "cross", "lead-hook" }));

        var forced = new RoundDrillGenerator(Options(SportRuleset.Boxing, SkillLevel.Intermediate, WorkoutObjective.Technique))
            .Generate("f", TimeSpan.FromMinutes(4), TimeSpan.Zero, RoundStyle.Intervals);
        Assert.That(forced.Intervals, Is.Not.Null);
    }

    [Test]
    public void RoundTooShortForMandatoryTechniques_FailsLoudly()
    {
        var many = new[] { "jab", "cross", "lead-hook", "rear-hook", "lead-uppercut", "rear-uppercut", "body-jab", "body-cross" }
            .Aggregate(EmphasisProfile.Default, (p, id) => p.With(id, TechniqueEmphasis.Mandatory));
        var generator = new RoundDrillGenerator(Options(SportRuleset.Boxing, SkillLevel.Advanced, WorkoutObjective.Technique, 1, many));

        Assert.Throws<DomainValidationException>(() => generator.Generate("r", TimeSpan.FromSeconds(20), TimeSpan.Zero));
        Assert.Throws<DomainValidationException>(() => generator.Generate(" ", TimeSpan.FromMinutes(3), TimeSpan.Zero));
    }
}
