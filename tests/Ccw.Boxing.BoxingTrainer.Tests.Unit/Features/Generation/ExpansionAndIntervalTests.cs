using Ccw.Boxing.BoxingTrainer.Domain.Generation;
using Ccw.Boxing.BoxingTrainer.Domain.Techniques;
using Ccw.Boxing.BoxingTrainer.Domain.Workouts;
using NUnit.Framework;

namespace Ccw.Boxing.BoxingTrainer.Tests.Unit.Features.Generation;

[TestFixture]
public sealed class ExpansionAndIntervalTests
{
    private static readonly TechniqueCatalog Catalog = TechniqueCatalog.Default;

    private static GenerationOptions Options(SportRuleset ruleset, SkillLevel skill, WorkoutObjective objective = WorkoutObjective.Technique, int intensity = 5, int seed = 1, EmphasisProfile? emphasis = null, bool conditioning = true) =>
        new(TransitionMatrix.Create(Catalog, ruleset, skill), objective, intensity, seed, emphasis, allowConditioning: conditioning);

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
    public void Expansion_EachStepExtendsThePreviousByOneValidLoopableTechnique(SportRuleset ruleset, SkillLevel skill)
    {
        for (var seed = 0; seed < 25; seed++)
        {
            var options = Options(ruleset, skill, seed: seed);
            var steps = new ProgressiveExpansionGenerator(options).Generate("exp", 5, TimeSpan.FromMinutes(2));

            Assert.That(steps, Has.Length.EqualTo(5));
            for (var i = 0; i < steps.Length; i++)
            {
                var ids = steps[i].Techniques.Select(t => t.TechniqueId).ToList();
                Assert.Multiple(() =>
                {
                    Assert.That(steps[i].Id, Is.EqualTo($"exp-{i + 1}"));
                    Assert.That(ids, Has.Count.EqualTo(i + 2));
                    Assert.That(steps[i].ExecutionMode, Is.EqualTo(DrillExecutionMode.CoachPacedRepetition));
                    Assert.That(new SequenceValidator(options.Matrix).Validate(ids, Catalog).IsValid, Is.True, string.Join(">", ids));
                    Assert.That(options.Matrix.IsValid(ids[^1], ids[0]), Is.True, string.Join(">", ids));
                    if (i > 0)
                    {
                        Assert.That(ids.Take(i + 1), Is.EqualTo(steps[i - 1].Techniques.Select(t => t.TechniqueId)));
                    }
                });
            }
        }
    }

    [Test]
    public void Expansion_IsDeterministic_RespectsEmphasisAndRequiredTechniques()
    {
        var emphasis = EmphasisProfile.Default.With("cross", TechniqueEmphasis.Excluded);
        var options = Options(SportRuleset.MuayThai, SkillLevel.Advanced, seed: 9, emphasis: emphasis);
        var required = Catalog.Get("rear-low-kick");

        var first = new ProgressiveExpansionGenerator(options).Generate("e", 6, TimeSpan.FromMinutes(3), [required]);
        var second = new ProgressiveExpansionGenerator(options).Generate("e", 6, TimeSpan.FromMinutes(3), [required]);

        Assert.That(first, Is.EqualTo(second));
        Assert.That(first[^1].Techniques.Select(t => t.TechniqueId), Does.Contain("rear-low-kick").And.Not.Contain("cross"));
    }

    [Test]
    public void Expansion_RejectsBadParameters()
    {
        var generator = new ProgressiveExpansionGenerator(Options(SportRuleset.Boxing, SkillLevel.Beginner));

        Assert.Throws<DomainValidationException>(() => generator.Generate("e", 0, TimeSpan.FromMinutes(1)));
        Assert.Throws<DomainValidationException>(() => generator.Generate("e", ProgressiveExpansionGenerator.MaxSteps + 1, TimeSpan.FromMinutes(1)));
        Assert.Throws<DomainValidationException>(() => generator.Generate("e", 4, TimeSpan.FromSeconds(3)));
    }

    [Test]
    public void IntervalPeriods_FollowObjectiveIntensityAndSkill()
    {
        (TimeSpan Work, TimeSpan Recovery) Periods(WorkoutObjective o, int intensity = 5, SkillLevel skill = SkillLevel.Intermediate) =>
            IntensityIntervalGenerator.Periods(Options(SportRuleset.Boxing, skill, o, intensity));

        Assert.Multiple(() =>
        {
            Assert.That(Periods(WorkoutObjective.Power).Recovery, Is.GreaterThanOrEqualTo(Periods(WorkoutObjective.Power).Work * 3));
            Assert.That(Periods(WorkoutObjective.SpeedAndExplosiveness).Recovery, Is.GreaterThan(Periods(WorkoutObjective.SpeedAndExplosiveness).Work * 2));
            Assert.That(Periods(WorkoutObjective.AerobicConditioning).Work, Is.GreaterThan(Periods(WorkoutObjective.HighIntensityConditioning).Work));
            Assert.That(Periods(WorkoutObjective.HighIntensityConditioning, 10).Work, Is.GreaterThan(Periods(WorkoutObjective.HighIntensityConditioning, 1).Work));
            Assert.That(Periods(WorkoutObjective.HighIntensityConditioning, 10).Recovery, Is.LessThan(Periods(WorkoutObjective.HighIntensityConditioning, 1).Recovery));
            Assert.That(Periods(WorkoutObjective.HighIntensityConditioning, 5, SkillLevel.Beginner).Recovery, Is.GreaterThan(Periods(WorkoutObjective.HighIntensityConditioning, 5, SkillLevel.Advanced).Recovery));
            Assert.That(Periods(WorkoutObjective.AerobicConditioning, 10, SkillLevel.Advanced).Recovery, Is.GreaterThanOrEqualTo(TimeSpan.FromSeconds(5)));
        });
    }

    [TestCaseSource(nameof(Scenarios))]
    public void IntervalBlocks_FitTheDurationAndHaveValidWorkDrills(SportRuleset ruleset, SkillLevel skill)
    {
        foreach (var objective in Enum.GetValues<WorkoutObjective>())
        {
            for (var intensity = 1; intensity <= 10; intensity += 3)
            {
                for (var seed = 0; seed < 4; seed++)
                {
                    var options = Options(ruleset, skill, objective, intensity, seed);
                    var duration = TimeSpan.FromMinutes(4);
                    var block = new IntensityIntervalGenerator(options).Generate("burst", duration);
                    var ids = block.WorkDrill.Techniques.Select(t => t.TechniqueId).ToList();

                    Assert.Multiple(() =>
                    {
                        Assert.That(block.Schedule.TotalDuration, Is.LessThanOrEqualTo(duration), $"{objective}");
                        Assert.That(block.Schedule.Repetitions, Is.GreaterThanOrEqualTo(1));
                        Assert.That(block.WorkDrill.Duration, Is.EqualTo(block.Schedule.WorkDuration));
                        Assert.That(block.WorkDrill.ExecutionMode, Is.EqualTo(DrillExecutionMode.Conditioning));
                        Assert.That(new SequenceValidator(options.Matrix).Validate(ids, Catalog).IsValid, Is.True, string.Join(">", ids));
                    });
                }
            }
        }
    }

    [Test]
    public void IntervalBlocks_UseConditioningOnlyWhenAllowedAndNeverWithRequiredStrikes()
    {
        bool AnyConditioning(bool allowed, IEnumerable<TechniqueDefinition>? required = null) =>
            Enumerable.Range(0, 60).Any(seed =>
            {
                var options = Options(SportRuleset.Boxing, SkillLevel.Intermediate, WorkoutObjective.HighIntensityConditioning, 6, seed, conditioning: allowed);
                return new IntensityIntervalGenerator(options).Generate("c", TimeSpan.FromMinutes(5), required).WorkDrill.Techniques.Any(t => t.Category == TechniqueCategory.Conditioning);
            });

        Assert.Multiple(() =>
        {
            Assert.That(AnyConditioning(true), Is.True);
            Assert.That(AnyConditioning(false), Is.False);
            Assert.That(AnyConditioning(true, [Catalog.Get("jab")]), Is.False);
        });
    }

    [Test]
    public void IntervalBlocks_AreDeterministicAndHonourEmphasisAndShortDurations()
    {
        var emphasis = EmphasisProfile.Default.With("jab", TechniqueEmphasis.Excluded).With("sprawl", TechniqueEmphasis.Excluded);
        var options = Options(SportRuleset.Boxing, SkillLevel.Beginner, WorkoutObjective.SpeedAndExplosiveness, 5, 3, emphasis);

        var a = new IntensityIntervalGenerator(options).Generate("b", TimeSpan.FromMinutes(3));
        var b = new IntensityIntervalGenerator(options).Generate("b", TimeSpan.FromMinutes(3));
        Assert.That(a, Is.EqualTo(b));
        Assert.That(a.WorkDrill.Techniques.Select(t => t.TechniqueId), Does.Not.Contain("jab"));

        var tiny = new IntensityIntervalGenerator(options).Generate("t", TimeSpan.FromSeconds(8));
        Assert.That(tiny.Schedule.Repetitions, Is.EqualTo(1));
        Assert.That(tiny.Schedule.TotalDuration, Is.LessThanOrEqualTo(TimeSpan.FromSeconds(8)));
        Assert.Throws<DomainValidationException>(() => new IntensityIntervalGenerator(options).Generate("z", TimeSpan.FromSeconds(2)));
    }
}
