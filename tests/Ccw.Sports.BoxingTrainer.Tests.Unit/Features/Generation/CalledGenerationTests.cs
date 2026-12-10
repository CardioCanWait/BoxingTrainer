using Ccw.Sports.BoxingTrainer.Domain.Generation;
using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Generation;

/// <summary>The evolving flow of called combinations and the rounds built from it.</summary>
[TestFixture]
public sealed class CalledGenerationTests
{
    private static readonly TechniqueCatalog Catalog = TechniqueCatalog.Default;

    private static GenerationOptions Options(SportRuleset ruleset, SkillLevel skill, int seed = 1, EmphasisProfile? emphasis = null,
        WorkoutObjective objective = WorkoutObjective.Technique, bool conditioning = true) =>
        new(TransitionMatrix.Create(Catalog, ruleset, skill), objective, 5, seed, emphasis, allowConditioning: conditioning);

    private static List<List<string>> Calls(GenerationOptions options, int count, int maxLength)
    {
        var flow = new CalledFlowGenerator(options);
        var random = options.CreateRandom("flow");
        return [.. Enumerable.Range(0, count).Select(_ => flow.Next(random, maxLength).Select(t => t.Id).ToList())];
    }

    private static IEnumerable<TestCaseData> Levels() =>
        from ruleset in SportRuleset.All
        from skill in Enum.GetValues<SkillLevel>()
        select new TestCaseData(ruleset, skill).SetName($"{{m}}({ruleset}@{skill})");

    [TestCaseSource(nameof(Levels))]
    public void Flow_RepeatsEachStageBeforeExtendingIt(SportRuleset ruleset, SkillLevel skill)
    {
        for (var seed = 0; seed < 20; seed++)
        {
            var calls = Calls(Options(ruleset, skill, seed), 60, 5);
            var stages = new List<(List<string> Call, int Repetitions)>();
            for (var index = 0; index < calls.Count;)
            {
                var end = index + 1;
                while (end < calls.Count && calls[end].SequenceEqual(calls[index]))
                {
                    end++;
                }

                stages.Add((calls[index], end - index));
                index = end;
            }

            foreach (var (call, repetitions) in stages.SkipLast(1))
            {
                var allowed = call.Count switch
                {
                    <= 2 => (Minimum: 2, Maximum: 3),
                    <= 4 => (Minimum: 3, Maximum: 5),
                    _ => (Minimum: 2, Maximum: 3),
                };
                Assert.That(repetitions, Is.InRange(allowed.Minimum, allowed.Maximum), $"seed {seed}, stage {string.Join(' ', call)}");
            }

            foreach (var (current, next) in stages.Zip(stages.Skip(1)))
            {
                var startsFreshCombination = next.Call.Count == 2 && current.Call.Count > 2;
                Assert.That(next.Call.Count, Is.EqualTo(current.Call.Count < 5 && !startsFreshCombination ? current.Call.Count + 1 : 2), $"seed {seed}");
                if (!startsFreshCombination && current.Call.Count < 5)
                {
                    Assert.That(next.Call.Take(current.Call.Count), Is.EqualTo(current.Call), $"seed {seed}");
                }
            }
        }
    }

    [TestCaseSource(nameof(Levels))]
    public void Flow_AllTransitionsValid(SportRuleset ruleset, SkillLevel skill)
    {
        var matrix = TransitionMatrix.Create(Catalog, ruleset, skill);
        for (var seed = 0; seed < 50; seed++)
        {
            foreach (var call in Calls(Options(ruleset, skill, seed), 30, 6))
            {
                var techniques = call.Select(matrix.Get).ToList();
                var text = $"seed {seed}: {string.Join(' ', call)}";
                Assert.Multiple(() =>
                {
                    Assert.That(call.Zip(call.Skip(1)).All(p => matrix.IsValid(p.First, p.Second)), Is.True, text);
                    Assert.That(techniques.Count(t => t.IsStrike), Is.GreaterThanOrEqualTo(2), text);
                    Assert.That(call.Count, Is.InRange(2, 6), text);
                    Assert.That(call.GroupBy(id => id).Max(g => g.Count()), Is.LessThanOrEqualTo(2), text);
                    Assert.That(techniques.Count(t => t.Category == TechniqueCategory.Defense), Is.LessThanOrEqualTo(1), text);
                    Assert.That(techniques[^1].Category, Is.Not.EqualTo(TechniqueCategory.Defense), text);
                    Assert.That(techniques.SkipLast(1).Select(t => t.Category), Does.Not.Contain(TechniqueCategory.Footwork), text);
                    Assert.That(techniques.Count(t => t.Category is TechniqueCategory.Kick or TechniqueCategory.Knee), Is.LessThanOrEqualTo(2), text);
                });
            }
        }
    }

    [Test]
    public void Flow_NeverUsesExcludedTechniques()
    {
        var emphasis = EmphasisProfile.Default.With("cross", TechniqueEmphasis.Excluded);

        Assert.That(Calls(Options(SportRuleset.Boxing, SkillLevel.Beginner, 2, emphasis), 60, 4).SelectMany(c => c), Does.Not.Contain("cross"));
    }

    [TestCaseSource(nameof(LowKickRulesets))]
    public void Flow_CanCallLowKickEvasionWhenLowKicksAreAllowed(SportRuleset ruleset)
    {
        var options = Options(ruleset, SkillLevel.Intermediate, seed: 42);
        var flow = new CalledFlowGenerator(options);
        var call = flow.TryNextWith(options.CreateRandom("flow"), 5, Catalog.Get("evade-low-kick"));

        Assert.That(call, Is.Not.Null);
        if (call is { } combination)
        {
            Assert.That(combination.Select(technique => technique.Id), Does.Contain("evade-low-kick"));
        }
    }

    private static IEnumerable<TestCaseData> LowKickRulesets() =>
    [
        new TestCaseData(SportRuleset.KickboxingK1).SetName("Flow_CanCallLowKickEvasionWhenLowKicksAreAllowed(Kickboxing)"),
        new TestCaseData(SportRuleset.MuayThai).SetName("Flow_CanCallLowKickEvasionWhenLowKicksAreAllowed(MuayThai)"),
    ];

    private static EmphasisProfile Only(params string[] allowed) =>
        Catalog.All.Where(t => !allowed.Contains(t.Id)).Aggregate(EmphasisProfile.Default, (p, t) => p.With(t.Id, TechniqueEmphasis.Excluded));

    [Test]
    public void Flow_SingleTechniquePool_ThrowsOrEnds()
    {
        Assert.Multiple(() =>
        {
            Assert.That(Calls(Options(SportRuleset.Boxing, SkillLevel.Beginner, 1, Only("jab")), 10, 4).SelectMany(c => c), Has.All.EqualTo("jab"), "a double jab is a combination");
            Assert.Throws<DomainValidationException>(() => Calls(Options(SportRuleset.Boxing, SkillLevel.Beginner, 1, Only("cross")), 1, 4));
            Assert.Throws<DomainValidationException>(() => Calls(Options(SportRuleset.Boxing, SkillLevel.Beginner, 1, Only("slip")), 1, 4));
        });
    }

    private static RoundPlan Round(GenerationOptions options, bool first = false, int seconds = 180) =>
        new CalledRoundGenerator(options).Generate("r1", TimeSpan.FromSeconds(seconds), TimeSpan.FromSeconds(60), first);

    [Test]
    public void Round_EndsWithThirtySecondFinisher()
    {
        var round = Round(Options(SportRuleset.KickboxingK1, SkillLevel.Intermediate));
        var finisher = round.Drills[^1];
        var flow = round.Drills[..^1];

        Assert.Multiple(() =>
        {
            Assert.That(round.Drills.Select(d => d.ExecutionMode), Has.All.EqualTo(DrillExecutionMode.CalledCombination));
            Assert.That(finisher.IsFinisher, Is.True);
            Assert.That(finisher.Duration, Is.EqualTo(TimeSpan.FromSeconds(30)));
            Assert.That(flow.Select(d => d.IsFinisher), Has.All.False);
            Assert.That(flow.Sum(d => d.Duration.TotalSeconds), Is.InRange(140, 150), "planned slots fill the flow");
            Assert.That(flow.Select(d => string.Join(' ', d.Techniques.Select(t => t.TechniqueId))), Does.Contain(string.Join(' ', finisher.Techniques.Select(t => t.TechniqueId))));
            Assert.That(finisher.Techniques.Select(t => t.TechniqueId).Distinct().Count(), Is.InRange(2, 3));
            Assert.That(finisher.PerformTime, Is.LessThan(TimeSpan.FromSeconds(8)));
        });
    }

    [Test]
    public void Round_TimesEveryCallByLevel()
    {
        var options = Options(SportRuleset.Boxing, SkillLevel.Beginner);

        var previous = Array.Empty<string>();
        foreach (var drill in Round(options).Drills[..^1])
        {
            var techniques = drill.Techniques.Select(t => Catalog.Get(t.TechniqueId)).ToList();
            var ids = techniques.Select(t => t.Id).ToArray();
            var memorised = previous.SequenceEqual(ids);
            Assert.Multiple(() =>
            {
                Assert.That(drill.CommandInterval, Is.EqualTo(TimeSpan.FromMilliseconds(450)));
                Assert.That(drill.PerformTime, Is.EqualTo(CallTiming.Perform(techniques, SkillLevel.Beginner, 5, memorised)));
                Assert.That(drill.Duration, Is.EqualTo(CallTiming.PlannedSpeech(techniques.Count, SkillLevel.Beginner) + CallTiming.AtNominalPace(drill.PerformTime!.Value)));
            });
            previous = ids;
        }
    }

    [Test]
    public void FirstRound_CallsShorterCombinations()
    {
        var options = Options(SportRuleset.Boxing, SkillLevel.Intermediate);

        Assert.That(Round(options, first: true).Drills.Max(d => d.Techniques.Length), Is.LessThanOrEqualTo(4));
        Assert.That(Enumerable.Range(0, 10).Max(s => Round(options.WithSeed(s)).Drills.Max(d => d.Techniques.Length)), Is.EqualTo(5));
    }

    [Test]
    public void FirstRound_CanCallKicks()
    {
        var categories = Round(Options(SportRuleset.KickboxingK1, SkillLevel.Intermediate), first: true)
            .Drills.SelectMany(d => d.Techniques).Select(t => t.Category).ToHashSet();

        Assert.That(categories, Does.Contain(TechniqueCategory.Kick));
    }

    [Test]
    public void Round_HostsMandatoryTechnique()
    {
        var emphasis = EmphasisProfile.Default.With("rear-elbow", TechniqueEmphasis.Mandatory).With("rear-high-kick", TechniqueEmphasis.Mandatory);
        for (var seed = 0; seed < 20; seed++)
        {
            var ids = Round(Options(SportRuleset.MuayThai, SkillLevel.Advanced, seed, emphasis), seconds: 120).Drills.SelectMany(d => d.Techniques).Select(t => t.TechniqueId);

            Assert.That(ids, Does.Contain("rear-elbow").And.Contain("rear-high-kick"), $"seed {seed}");
        }
    }

    [Test]
    public void Round_ForConditioning_AddsAShortExerciseInEachFullMinute()
    {
        var round = Round(Options(SportRuleset.Boxing, SkillLevel.Intermediate, objective: WorkoutObjective.HighIntensityConditioning));
        var exercises = round.Drills.Where(d => d.ExecutionMode == DrillExecutionMode.Conditioning).ToList();

        Assert.Multiple(() =>
        {
            Assert.That(exercises, Has.Count.EqualTo(2), "two full minutes before the finisher");
            Assert.That(exercises.Select(d => d.Duration), Has.All.EqualTo(TimeSpan.FromSeconds(20)));
            Assert.That(exercises.SelectMany(d => d.Techniques).Select(t => t.Category), Has.All.EqualTo(TechniqueCategory.Conditioning));
            Assert.That(round.Drills[^1].IsFinisher, Is.True);
        });
    }

    [Test]
    public void Round_ForConditioningWithoutPermission_HasNoExercises() =>
        Assert.That(Round(Options(SportRuleset.Boxing, SkillLevel.Intermediate, objective: WorkoutObjective.HighIntensityConditioning, conditioning: false)).Drills
            .Select(d => d.ExecutionMode), Has.All.EqualTo(DrillExecutionMode.CalledCombination));

    [TestCase(90, 1)]
    [TestCase(150, 2)]
    [TestCase(180, 2)]
    [TestCase(210, 3)]
    public void Round_ForConditioning_PlacesEveryExerciseWhateverTheCallsLast(int seconds, int exercises)
    {
        foreach (var skill in Enum.GetValues<SkillLevel>())
        {
            for (var seed = 0; seed < 30; seed++)
            {
                var round = Round(Options(SportRuleset.Boxing, skill, seed, objective: WorkoutObjective.MixedConditioning), seconds: seconds);

                Assert.That(round.Drills.Count(d => d.ExecutionMode == DrillExecutionMode.Conditioning), Is.EqualTo(exercises), $"{skill}, seed {seed}");
            }
        }
    }

    [Test]
    public void Round_PlacesAMandatoryExerciseEvenWhenTheFlowIsShort()
    {
        var emphasis = EmphasisProfile.Default.With("burpee", TechniqueEmphasis.Mandatory);
        for (var seed = 0; seed < 20; seed++)
        {
            var round = Round(Options(SportRuleset.Boxing, SkillLevel.Intermediate, seed, emphasis), seconds: 60);

            Assert.That(round.Drills.SelectMany(d => d.Techniques).Select(t => t.TechniqueId), Does.Contain("burpee"), $"seed {seed}");
        }
    }

    [Test]
    public void Round_RefusesAMandatoryExerciseWhenConditioningIsOff() =>
        Assert.Throws<DomainValidationException>(() => Round(Options(SportRuleset.Boxing, SkillLevel.Intermediate,
            emphasis: EmphasisProfile.Default.With("burpee", TechniqueEmphasis.Mandatory), conditioning: false)));

    [Test]
    public void Round_RefusesMoreMandatoryExercisesThanItCanHold()
    {
        var emphasis = EmphasisProfile.Default.With("burpee", TechniqueEmphasis.Mandatory).With("sprawl", TechniqueEmphasis.Mandatory);

        Assert.Throws<DomainValidationException>(() => Round(Options(SportRuleset.Boxing, SkillLevel.Intermediate, emphasis: emphasis), seconds: 60));
    }

    [Test]
    public void Round_TooShortForAFinisher_IsAllFlow()
    {
        var round = Round(Options(SportRuleset.Boxing, SkillLevel.Beginner), seconds: 45);

        Assert.That(round.Drills.Select(d => d.IsFinisher), Has.All.False);
        Assert.That(round.Drills, Is.Not.Empty);
    }

    [Test]
    public void Round_IsReproducibleFromItsSeed()
    {
        var options = Options(SportRuleset.MuayThai, SkillLevel.Advanced, 11);

        Assert.That(Round(options), Is.EqualTo(Round(options)));
        Assert.That(Round(options.WithSeed(12)), Is.Not.EqualTo(Round(options)));
    }
}
