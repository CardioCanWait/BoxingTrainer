using Ccw.Boxing.BoxingTrainer.Domain.Generation;
using Ccw.Boxing.BoxingTrainer.Domain.Techniques;
using Ccw.Boxing.BoxingTrainer.Domain.Workouts;
using NUnit.Framework;

namespace Ccw.Boxing.BoxingTrainer.Tests.Unit.Features.Generation;

[TestFixture]
public sealed class CoachAndSelfPacedDrillTests
{
    private static readonly TechniqueCatalog Catalog = TechniqueCatalog.Default;

    private static GenerationOptions Options(SportRuleset ruleset, SkillLevel skill, WorkoutObjective objective = WorkoutObjective.Technique, int intensity = 5, int seed = 1) =>
        new(TransitionMatrix.Create(Catalog, ruleset, skill), objective, intensity, seed);

    private static void AssertValidSequence(DrillPlan drill, GenerationOptions options) =>
        Assert.That(new SequenceValidator(options.Matrix).Validate(drill.Techniques.Select(t => t.TechniqueId), Catalog).IsValid, Is.True,
            string.Join(">", drill.Techniques.Select(t => t.TechniqueId)));

    public static IEnumerable<TestCaseData> Scenarios()
    {
        foreach (var ruleset in SportRuleset.All)
        {
            foreach (var skill in Enum.GetValues<SkillLevel>())
            {
                yield return new TestCaseData(ruleset, skill).SetName($"{ruleset}@{skill}");
            }
        }
    }

    [TestCaseSource(nameof(Scenarios))]
    public void CoachPacedModes_ProduceValidDrillsWithCoherentTiming(SportRuleset ruleset, SkillLevel skill)
    {
        foreach (var objective in Enum.GetValues<WorkoutObjective>())
        {
            var options = Options(ruleset, skill, objective);
            var generator = new CoachPacedDrillGenerator(options);
            foreach (var mode in new[] { DrillExecutionMode.IndividualCommands, DrillExecutionMode.ContinuousSequence, DrillExecutionMode.CoachPacedRepetition })
            {
                var drill = generator.Generate("d1", mode, TimeSpan.FromMinutes(2));

                AssertValidSequence(drill, options);
                Assert.Multiple(() =>
                {
                    Assert.That(drill.ExecutionMode, Is.EqualTo(mode));
                    Assert.That(drill.RepeatInterval.HasValue, Is.EqualTo(mode == DrillExecutionMode.CoachPacedRepetition));
                    Assert.That(drill.CommandInterval, Is.GreaterThanOrEqualTo(TimeSpan.FromMilliseconds(600)));
                    if (drill.RepeatInterval is { } repeat)
                    {
                        Assert.That(repeat, Is.GreaterThan(drill.CommandInterval * drill.Techniques.Length));
                        Assert.That(options.Matrix.IsValid(drill.Techniques[^1].TechniqueId, drill.Techniques[0].TechniqueId), Is.True);
                    }
                });
            }
        }
    }

    [Test]
    public void ContinuousSequences_AreLongerThanIndividualCombinations()
    {
        var options = Options(SportRuleset.MuayThai, SkillLevel.Advanced);
        var generator = new CoachPacedDrillGenerator(options);
        var continuous = Enumerable.Range(0, 20).Select(i => generator.Generate("c" + i, DrillExecutionMode.ContinuousSequence, TimeSpan.FromMinutes(2)).Techniques.Length);
        var individual = Enumerable.Range(0, 20).Select(i => generator.Generate("i" + i, DrillExecutionMode.IndividualCommands, TimeSpan.FromMinutes(2)).Techniques.Length);

        Assert.That(continuous.Min(), Is.GreaterThan(individual.Min()));
    }

    [Test]
    public void SelfPacedDrill_IsLoopableTimeBasedAndHasNoRepeatCadence()
    {
        foreach (var ruleset in SportRuleset.All)
        {
            var options = Options(ruleset, SkillLevel.Intermediate);
            var drill = new SelfPacedDrillGenerator(options).Generate("s1", TimeSpan.FromSeconds(30));

            AssertValidSequence(drill, options);
            Assert.Multiple(() =>
            {
                Assert.That(drill.ExecutionMode, Is.EqualTo(DrillExecutionMode.TimedSelfPacedRepetition));
                Assert.That(drill.RepeatInterval, Is.Null);
                Assert.That(drill.Duration, Is.EqualTo(TimeSpan.FromSeconds(30)));
                Assert.That(options.Matrix.IsValid(drill.Techniques[^1].TechniqueId, drill.Techniques[0].TechniqueId), Is.True);
            });
        }
    }

    [Test]
    public void SameSeed_ReproducesDrills_AndDrillIdsAreIndependentStreams()
    {
        DrillPlan Make(int seed, string id) => new CoachPacedDrillGenerator(Options(SportRuleset.MuayThai, SkillLevel.Advanced, seed: seed))
            .Generate(id, DrillExecutionMode.CoachPacedRepetition, TimeSpan.FromMinutes(1));

        Assert.That(Make(5, "a"), Is.EqualTo(Make(5, "a")));
        Assert.That(Enumerable.Range(0, 10).Select(i => string.Join(">", Make(i, "a").Techniques.Select(t => t.TechniqueId))).Distinct().Count(), Is.GreaterThan(6));
        Assert.That(Enumerable.Range(0, 10).Select(i => string.Join(">", Make(5, "d" + i).Techniques.Select(t => t.TechniqueId))).Distinct().Count(), Is.GreaterThan(6));
    }

    [Test]
    public void Timing_ShrinksWithSkillAndIntensity_ButRespectsRecoveryFloors()
    {
        var jab = new[] { Catalog.Get("jab") };
        var committed = new[] { Catalog.Get("cross") };
        TimeSpan Interval(SkillLevel skill, int intensity, WorkoutObjective objective, TechniqueDefinition[] t) =>
            DrillTiming.CommandInterval(Options(SportRuleset.Boxing, skill, objective, intensity), t);

        Assert.Multiple(() =>
        {
            Assert.That(Interval(SkillLevel.Beginner, 5, WorkoutObjective.Technique, jab), Is.GreaterThan(Interval(SkillLevel.Advanced, 5, WorkoutObjective.Technique, jab)));
            Assert.That(Interval(SkillLevel.Intermediate, 1, WorkoutObjective.Power, jab), Is.GreaterThan(Interval(SkillLevel.Intermediate, 10, WorkoutObjective.Power, jab)));
            Assert.That(Interval(SkillLevel.Advanced, 10, WorkoutObjective.SpeedAndExplosiveness, committed), Is.GreaterThanOrEqualTo(TimeSpan.FromSeconds(1)));
            Assert.That(Interval(SkillLevel.Advanced, 10, WorkoutObjective.SpeedAndExplosiveness, jab), Is.GreaterThanOrEqualTo(TimeSpan.FromMilliseconds(600)));
            Assert.That(Interval(SkillLevel.Beginner, 3, WorkoutObjective.Technique, jab).Ticks % TimeSpan.TicksPerMillisecond, Is.EqualTo(0));
            Assert.That(Interval(SkillLevel.Beginner, 3, WorkoutObjective.Technique, jab).TotalMilliseconds % 100, Is.EqualTo(0));
        });
    }

    [Test]
    public void TooShortDrills_AreRejected_AndRequiredTechniquesIncluded()
    {
        var options = Options(SportRuleset.Boxing, SkillLevel.Beginner);

        Assert.Throws<DomainValidationException>(() => new CoachPacedDrillGenerator(options).Generate("x", DrillExecutionMode.CoachPacedRepetition, TimeSpan.FromSeconds(2)));
        Assert.Throws<DomainValidationException>(() => new SelfPacedDrillGenerator(options).Generate("x", TimeSpan.FromSeconds(1)));
        Assert.Throws<DomainValidationException>(() => new CoachPacedDrillGenerator(options).Generate("x", DrillExecutionMode.Conditioning, TimeSpan.FromMinutes(1)));

        var drill = new SelfPacedDrillGenerator(options).Generate("r", TimeSpan.FromMinutes(1), [Catalog.Get("lead-hook")]);
        Assert.That(drill.Techniques.Select(t => t.TechniqueId), Does.Contain("lead-hook"));
    }
}
