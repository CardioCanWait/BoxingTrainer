using System.Collections.Immutable;
using Ccw.Sports.BoxingTrainer.Domain.Generation;
using Ccw.Sports.BoxingTrainer.Domain.Planning;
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
        foreach (var maxLength in new[] { 4, 5 })
        {
            for (var seed = 0; seed < 20; seed++)
            {
                var calls = Calls(Options(ruleset, skill, seed), 60, maxLength);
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
                        <= 2 => (Minimum: 2, Maximum: 2),
                        <= 4 => (Minimum: 3, Maximum: 5),
                        _ => (Minimum: 2, Maximum: 3),
                    };
                    Assert.That(repetitions, Is.InRange(allowed.Minimum, allowed.Maximum), $"max {maxLength}, seed {seed}, stage {string.Join(' ', call)}");
                }

                foreach (var (current, next) in stages.Zip(stages.Skip(1)))
                {
                    var extendsCurrent = next.Call.Count > current.Call.Count
                        && next.Call.Take(current.Call.Count).SequenceEqual(current.Call);
                    if (extendsCurrent)
                    {
                        Assert.That(next.Call.Count, Is.LessThanOrEqualTo(maxLength), $"max {maxLength}, seed {seed}");
                    }
                    else
                    {
                        Assert.That(next.Call.Count, Is.AnyOf(2, 3), $"max {maxLength}, seed {seed}");
                    }
                }
            }
        }
    }

    [Test]
    public void Flow_SeedsFromOwnerSuppliedProgressionFamilies()
    {
        var sourceProgression = new[] { "lead-teep", "jab", "cross", "rear-low-kick" };
        var found = Enumerable.Range(0, 40).Any(seed =>
        {
            var calls = Calls(Options(SportRuleset.KickboxingK1, SkillLevel.Intermediate, seed), 30, 5);
            var stages = calls.Aggregate(new List<List<string>>(), (result, call) =>
            {
                if (result.Count == 0 || !result[^1].SequenceEqual(call))
                {
                    result.Add(call);
                }

                return result;
            });
            var expected = Enumerable.Range(2, sourceProgression.Length - 1)
                .Select(length => sourceProgression.Take(length).ToArray())
                .ToArray();
            return Enumerable.Range(0, Math.Max(0, stages.Count - expected.Length + 1)).Any(start =>
                stages.Skip(start).Take(expected.Length).Select(stage => stage.ToArray())
                    .Zip(expected).All(pair => pair.First.SequenceEqual(pair.Second)));
        });

        Assert.That(found, Is.True, "the supplied Teep-Reset Rhythm Chain is a generator family");
    }

    [Test]
    public void BeginnerAndIntermediateRounds_UseValidPrefixesOfLongerOwnerFamilies()
    {
        var beginnerBoxingFamily = new[] { "jab", "cross", "lead-hook", "rear-uppercut", "cross" };
        var beginnerPrefixFound = Enumerable.Range(0, 40).Any(seed =>
            Calls(Options(SportRuleset.Boxing, SkillLevel.Beginner, seed), 40, 4)
                .Any(call => call.SequenceEqual(beginnerBoxingFamily.Take(4))));

        var intermediateKickboxingFamily = new[] { "jab", "cross", "lead-body-hook", "rear-low-kick", "cross", "jab" };
        var intermediatePrefixFound = Enumerable.Range(0, 40).Any(seed =>
            Calls(Options(SportRuleset.KickboxingK1, SkillLevel.Intermediate, seed), 40, 5)
                .Any(call => call.SequenceEqual(intermediateKickboxingFamily.Take(5))));

        Assert.Multiple(() =>
        {
            Assert.That(beginnerPrefixFound, Is.True, "Beginner Boxing can use the authored four-move prefix within its length limit");
            Assert.That(intermediatePrefixFound, Is.True, "Intermediate Kickboxing can use an authored five-move prefix of a longer family");
        });
    }

    [Test]
    public void IntermediateBoxing_RetainsFamilyVarietyAcrossSeeds()
    {
        var calls = Enumerable.Range(0, 20)
            .SelectMany(seed => Calls(Options(SportRuleset.Boxing, SkillLevel.Intermediate, seed), 40, 5))
            .ToArray();
        string[][] expectedFamilies =
        [
            ["jab", "cross", "lead-hook", "rear-uppercut", "cross"],
            ["jab", "cross", "lead-hook", "lead-body-hook", "cross"],
            ["jab", "body-cross", "lead-hook", "rear-uppercut", "lead-hook"],
        ];
        var reachableFamilies = expectedFamilies.Count(family => calls.Any(call => call.SequenceEqual(family)));

        Assert.That(reachableFamilies, Is.EqualTo(expectedFamilies.Length), "Intermediate Boxing retains three distinct eligible authored five-move families");
    }

    [Test]
    public void BoostedTechniqueOutsideOwnerFamilies_CanAppearInProgressiveFreeFormCalls()
    {
        var emphasis = EmphasisProfile.Default.With("body-jab", TechniqueEmphasis.Boosted);
        var found = Enumerable.Range(0, 20).Any(seed =>
            Calls(Options(SportRuleset.KickboxingK1, SkillLevel.Advanced, seed, emphasis), 50, 7)
                .Any(call => call.Contains("body-jab", StringComparer.Ordinal)));

        Assert.That(found, Is.True, "a boosted callable technique outside the authored families remains selectable");
    }

    [Test]
    public void AdvancedFlow_CanReachTheCompleteFourLevelOverload()
    {
        var sourceProgression = new[] { "jab", "cross", "lead-hook", "rear-low-kick", "cross", "lead-uppercut", "rear-high-kick" };
        var found = Enumerable.Range(0, 100).Any(seed =>
            Calls(Options(SportRuleset.KickboxingK1, SkillLevel.Advanced, seed), 50, 7)
                .Any(call => call.SequenceEqual(sourceProgression)));

        Assert.That(found, Is.True, "advanced kickboxing can grow through the supplied seven-strike combination");
    }

    [Test]
    public void AdvancedKickboxingWorkout_CanCallTheCompleteFourLevelOverload()
    {
        var source = new[] { "jab", "cross", "lead-hook", "rear-low-kick", "cross", "lead-uppercut", "rear-high-kick" };
        var found = Enumerable.Range(0, 100).Any(seed =>
        {
            var request = new WorkoutPlanRequest(CombatSport.Kickboxing, SkillLevel.Advanced, WorkoutObjective.Technique,
                ProgressionStrategy.TechnicalProgression, 1, TimeSpan.FromMinutes(3), 5, seed, "k-1",
                includeWarmUp: false, includeCoolDown: false, allowConditioning: false);
            var plan = new WorkoutPlanner().Plan(request);
            return plan.Rounds.SelectMany(round => round.Drills)
                .Where(drill => drill.ExecutionMode == DrillExecutionMode.CalledCombination)
                .Any(drill => drill.Techniques.Select(technique => technique.TechniqueId).SequenceEqual(source));
        });

        Assert.That(found, Is.True, "a planned advanced kickboxing round can call the full approved seven-strike overload");
    }

    [TestCaseSource(nameof(AdvancedSportFamilies))]
    public void AdvancedFlow_CanReachSeveralSportAppropriateSourceFamilies(SportRuleset ruleset, string[][] expectedFamilies)
    {
        var calls = Enumerable.Range(0, 40)
            .SelectMany(seed => Calls(Options(ruleset, SkillLevel.Advanced, seed), 70, 7))
            .ToArray();

        foreach (var expected in expectedFamilies)
        {
            Assert.That(calls.Any(call => call.SequenceEqual(expected)), Is.True,
                $"{ruleset} can reach {string.Join(' ', expected)}");
        }
    }

    [Test]
    public void TryNextWith_AlwaysReturnsACombinationContainingTheRequiredTechnique()
    {
        var options = Options(SportRuleset.KickboxingK1, SkillLevel.Advanced, seed: 0);
        var random = options.CreateRandom("flow");
        var flow = new CalledFlowGenerator(options);
        _ = flow.Next(random, 7);
        var required = Catalog.Get("rear-high-kick");
        var call = flow.TryNextWith(random, 7, required);

        Assert.That(call, Is.Not.Null);
        Assert.That(call!.Value, Does.Contain(required));
    }

    [Test]
    public void ShortBeginnerRound_DoesNotStarveMultipleMandatoryTechniques()
    {
        var emphasis = EmphasisProfile.Default
            .With("jab", TechniqueEmphasis.Mandatory)
            .With("cross", TechniqueEmphasis.Mandatory)
            .With("lead-hook", TechniqueEmphasis.Mandatory);

        for (var seed = 0; seed < 20; seed++)
        {
            var options = Options(SportRuleset.Boxing, SkillLevel.Beginner, seed, emphasis);
            var round = new CalledRoundGenerator(options).Generate($"short-{seed}", TimeSpan.FromSeconds(60), TimeSpan.FromSeconds(20), firstOfSeveral: false);
            var called = round.Drills.Where(drill => drill.ExecutionMode == DrillExecutionMode.CalledCombination)
                .SelectMany(drill => drill.Techniques).Select(technique => technique.TechniqueId).ToHashSet(StringComparer.Ordinal);

            Assert.That(called, Does.Contain("jab").And.Contain("cross").And.Contain("lead-hook"), $"seed {seed}");
        }
    }

    [Test]
    public void Round_RepeatsPendingMandatoryStageWhenThereIsTimeBeforeTheNextRequiredTechnique()
    {
        var emphasis = EmphasisProfile.Default
            .With("jab", TechniqueEmphasis.Mandatory)
            .With("rear-high-kick", TechniqueEmphasis.Mandatory);
        var options = Options(SportRuleset.KickboxingK1, SkillLevel.Advanced, seed: 33, emphasis);
        var round = new CalledRoundGenerator(options).Generate("mandatory-stage", TimeSpan.FromSeconds(180), TimeSpan.Zero, firstOfSeveral: false);
        var calls = round.Drills.Where(drill => drill.ExecutionMode == DrillExecutionMode.CalledCombination && !drill.IsFinisher)
            .Select(drill => drill.Techniques.Select(technique => technique.TechniqueId).ToArray()).ToArray();
        var firstContainingJab = Array.FindIndex(calls, call => call.Contains("jab", StringComparer.Ordinal));
        var firstContainingHighKick = Array.FindIndex(calls, call => call.Contains("rear-high-kick", StringComparer.Ordinal));

        Assert.Multiple(() =>
        {
            Assert.That(firstContainingJab, Is.GreaterThanOrEqualTo(0));
            Assert.That(firstContainingHighKick, Is.GreaterThan(firstContainingJab));
            Assert.That(calls[firstContainingJab + 1], Is.EqualTo(calls[firstContainingJab]), "the first required stage gets its authored repetition before the next mandatory technique");
        });
    }

    [Test]
    public void BeginnerBoxing_FreeFormCallsDoNotBorrowLongCommittedRunsFromAnIneligibleFamily()
    {
        for (var seed = 0; seed < 20; seed++)
        {
            var options = Options(SportRuleset.Boxing, SkillLevel.Beginner, seed,
                Only("jab", "body-cross", "lead-hook", "rear-hook"));
            foreach (var call in Calls(options, 40, 4))
            {
                var committedRun = call.Select(Catalog.Get).Aggregate((Current: 0, Maximum: 0), (state, technique) =>
                {
                    var current = technique.Cadence == TechniqueCadence.Committed ? state.Current + 1 : 0;
                    return (current, Math.Max(state.Maximum, current));
                }).Maximum;
                Assert.That(committedRun, Is.LessThanOrEqualTo(2), $"seed {seed}: {string.Join(' ', call)}");
            }
        }
    }

    private static IEnumerable<TestCaseData> AdvancedSportFamilies()
    {
        yield return new TestCaseData(SportRuleset.Boxing, new[]
        {
            new[] { "jab", "cross", "lead-hook", "rear-uppercut", "cross" },
            new[] { "jab", "body-cross", "lead-hook", "rear-uppercut", "lead-hook", "cross" },
            new[] { "slip", "cross", "lead-hook", "cross", "roll", "lead-hook" },
        }).SetName("AdvancedBoxing_ProgressionsRemainReachable");
        yield return new TestCaseData(SportRuleset.KickboxingFullContact, new[]
        {
            new[] { "jab", "cross", "lead-hook", "rear-uppercut", "cross" },
            new[] { "jab", "body-cross", "lead-hook", "rear-uppercut", "lead-hook", "cross" },
        }).SetName("AdvancedFullContact_ProgressionsRemainReachable");
        yield return new TestCaseData(SportRuleset.KickboxingK1, new[]
        {
            new[] { "jab", "cross", "lead-hook", "rear-low-kick", "cross", "lead-uppercut", "rear-high-kick" },
            new[] { "lead-teep", "jab", "cross", "rear-low-kick" },
        }).SetName("AdvancedK1_ProgressionsRemainReachable");
        yield return new TestCaseData(SportRuleset.MuayThai, new[]
        {
            new[] { "jab", "cross", "lead-elbow", "rear-elbow", "rear-knee" },
            new[] { "jab", "cross", "rear-middle-kick", "lead-knee", "rear-elbow" },
        }).SetName("AdvancedMuayThai_ElbowAndKneeProgressionsRemainReachable");
    }

    [TestCaseSource(nameof(Levels))]
    public void Flow_AllTransitionsValid(SportRuleset ruleset, SkillLevel skill)
    {
        var matrix = TransitionMatrix.Create(Catalog, ruleset, skill);
        var maxLength = skill == SkillLevel.Advanced ? 7 : 6;
        string[][] threeCrossFamilies =
        [
            ["jab", "cross", "lead-hook", "cross", "lead-uppercut", "cross", "lead-hook"],
            ["jab", "cross", "lead-hook", "pivot", "cross", "lead-hook", "cross"],
        ];
        var twoDefenseFamily = new[] { "slip", "cross", "lead-hook", "cross", "roll", "lead-hook" };
        for (var seed = 0; seed < 50; seed++)
        {
            foreach (var call in Calls(Options(ruleset, skill, seed), 30, maxLength))
            {
                var techniques = call.Select(matrix.Get).ToList();
                var text = $"seed {seed}: {string.Join(' ', call)}";
                Assert.Multiple(() =>
                {
                    Assert.That(call.Zip(call.Skip(1)).All(p => matrix.IsValid(p.First, p.Second)), Is.True, text);
                    Assert.That(techniques.Count(t => t.IsStrike), Is.GreaterThanOrEqualTo(2), text);
                    Assert.That(call.Count, Is.InRange(2, maxLength), text);
                    var maxRepeats = call.GroupBy(id => id).Max(g => g.Count());
                    var allowedThreeCrosses = call.Count(id => id == "cross") == 3
                        && threeCrossFamilies.Any(family => family.Take(call.Count).SequenceEqual(call));
                    Assert.That(maxRepeats <= 2 || allowedThreeCrosses, Is.True, text);
                    var allowedTwoDefenses = call.SequenceEqual(twoDefenseFamily);
                    Assert.That(techniques.Count(t => t.Category == TechniqueCategory.Defense), Is.LessThanOrEqualTo(allowedTwoDefenses ? 2 : 1), text);
                    Assert.That(techniques[^1].Category, Is.Not.EqualTo(TechniqueCategory.Defense), text);
                    Assert.That(techniques.SkipLast(1).Where(t => t.Category == TechniqueCategory.Footwork).Select(t => t.Id)
                        .All(id => id == "pivot"), Is.True, text);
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

    [Test]
    public void Flow_NextWithRepeatsTheRequiredStageBeforeContinuing()
    {
        var options = Options(SportRuleset.MuayThai, SkillLevel.Intermediate, seed: 12);
        var flow = new CalledFlowGenerator(options);
        var random = options.CreateRandom("flow");
        var required = flow.NextWith(random, 6, Catalog.Get("rear-elbow"));

        Assert.That(required.Select(technique => technique.Id), Does.Contain("rear-elbow"));
        Assert.That(flow.Next(random, 6), Is.EqualTo(required));
    }

    [Test]
    public void Flow_FrontKickMayOpenButNeverFollowsCloseRangeStrikes()
    {
        var observedOpeners = 0;
        foreach (var ruleset in new[] { SportRuleset.KickboxingK1, SportRuleset.MuayThai })
        {
            foreach (var seed in new[] { 183, 41, 97, 202 })
            {
                var options = Options(ruleset, SkillLevel.Intermediate, seed: seed);
                var flow = new CalledFlowGenerator(options);
                var random = options.CreateRandom("front-kick-placement");
                for (var call = 0; call < 300; call++)
                {
                    var combination = flow.Next(random, 7);
                    for (var index = 0; index < combination.Length; index++)
                    {
                        if (!combination[index].IsFrontKick)
                        {
                            continue;
                        }

                        Assert.That(combination.Take(index).Any(technique => technique.Category is TechniqueCategory.Punch or TechniqueCategory.Elbow or TechniqueCategory.Knee), Is.False);
                        if (index == 0) observedOpeners++;
                    }
                }
            }
        }

        Assert.That(observedOpeners, Is.GreaterThan(0), "front-kick openers remain available in generated combinations");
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

    [TestCaseSource(nameof(Levels))]
    public void Flow_OpensAwayFromCloseRange(SportRuleset ruleset, SkillLevel skill)
    {
        for (var seed = 0; seed < 10; seed++)
        {
            var options = Options(ruleset, skill, seed);
            var calls = Calls(options, 30, 7);

            Assert.Multiple(() =>
            {
                foreach (var call in calls)
                {
                    Assert.That(Catalog.Get(call[0]).Range, Is.Not.EqualTo(TechniqueRange.Close), $"{ruleset}@{skill}, seed {seed}, {string.Join(' ', call)}");
                }
            });
        }
    }

    [Test]
    public void Round_FirstRoundStartsWithHandsAndAvoidsHighKickOpeners()
    {
        var options = Options(SportRuleset.KickboxingK1, SkillLevel.Advanced, seed: 53);
        var round = new CalledRoundGenerator(options).Generate("intro", TimeSpan.FromSeconds(180), TimeSpan.Zero,
            firstOfSeveral: true, firstRound: true);
        var calls = round.Drills.Where(drill => !drill.IsFinisher && !IsStandaloneFrontKick(drill))
            .Select(drill => drill.Techniques.Select(technique => Catalog.Get(technique.TechniqueId)).ToArray())
            .DistinctBy(call => string.Join(' ', call.Select(technique => technique.Id)))
            .ToArray();
        var jabOrCrossOpeners = calls.Count(call => call[0].Id is "jab" or "cross");

        Assert.Multiple(() =>
        {
            Assert.That(calls, Is.Not.Empty);
            Assert.That(calls.All(call => call[0].Category == TechniqueCategory.Punch), Is.True);
            Assert.That(calls.All(call => call[0].Category != TechniqueCategory.Kick || call[0].TargetLevel != TargetLevel.High), Is.True);
            Assert.That(jabOrCrossOpeners, Is.GreaterThan(calls.Length / 2));
        });
    }

    private static RoundPlan Round(GenerationOptions options, bool first = false, int seconds = 180) =>
        new CalledRoundGenerator(options).Generate("r1", TimeSpan.FromSeconds(seconds), TimeSpan.FromSeconds(60), first);

    private static bool IsStandaloneFrontKick(DrillPlan drill) => drill.Techniques.Length == 1
        && Catalog.Get(drill.Techniques[0].TechniqueId).IsFrontKick;

    [Test]
    public void Round_CanPlaceStandaloneFrontKickInterruptionsBetweenCombinations()
    {
        var rounds = Enumerable.Range(0, 40)
            .Select(seed => Round(Options(SportRuleset.KickboxingK1, SkillLevel.Intermediate, seed)))
            .ToArray();
        var interruptions = rounds.SelectMany(round => round.Drills.Select((drill, index) => (drill, index, round.Drills)))
            .Where(item => !item.drill.IsFinisher && IsStandaloneFrontKick(item.drill))
            .ToArray();

        Assert.That(interruptions, Is.Not.Empty, "kickboxing rounds can select separate teep interruptions");
        Assert.That(interruptions.All(item => item.index > 0 && item.index < item.Drills.Length - 1
            && !IsStandaloneFrontKick(item.Drills[item.index - 1])
            && !IsStandaloneFrontKick(item.Drills[item.index + 1])), Is.True,
            "each teep is a separate drill between combinations");
    }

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
            if (IsStandaloneFrontKick(drill))
            {
                Assert.That(drill.PerformTime, Is.EqualTo(CallTiming.Perform([Catalog.Get(drill.Techniques[0].TechniqueId)], SkillLevel.Beginner, 5, memorised: false)));
                continue;
            }

            var techniques = drill.Techniques.Select(t => Catalog.Get(t.TechniqueId)).ToList();
            var ids = techniques.Select(t => t.Id).ToArray();
            var memorised = previous.SequenceEqual(ids);
            Assert.Multiple(() =>
            {
                Assert.That(drill.CommandInterval, Is.EqualTo(TimeSpan.FromMilliseconds(450)));
                Assert.That(drill.PerformTime, Is.EqualTo(CallTiming.Perform(techniques, SkillLevel.Beginner, 5, memorised)));
                Assert.That(drill.Duration, Is.EqualTo(CallTiming.PlannedSpeech(techniques.Count) + CallTiming.AtNominalPace(drill.PerformTime!.Value)));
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
    public void SpeedAndPowerCalls_AreShortAndFinishWithACommittedStrikeThatIsNotAJabOrHighKick([Range(0, 29)] int seed)
    {
        var round = Round(Options(SportRuleset.MuayThai, SkillLevel.Advanced, seed, objective: WorkoutObjective.SpeedAndPower), seconds: 120);
        var calls = round.Drills.Where(drill => drill.ExecutionMode == DrillExecutionMode.CalledCombination && !IsStandaloneFrontKick(drill))
            .Select(drill => drill.Techniques.Select(technique => Catalog.Get(technique.TechniqueId)).ToArray()).ToArray();

        Assert.That(calls, Has.All.Matches<TechniqueDefinition[]>(call => call.Length is >= 2 and <= 4
            && call[^1].Cadence == TechniqueCadence.Committed
            && call[^1].Id != "jab"
            && !(call[^1].Category == TechniqueCategory.Kick && call[^1].TargetLevel == TargetLevel.High)));
    }

    [Test]
    public void SpeedAndPowerCalls_AddThreeSecondsAtNormalPace([Range(0, 9)] int seed)
    {
        var drill = Round(Options(SportRuleset.KickboxingK1, SkillLevel.Advanced, seed, objective: WorkoutObjective.SpeedAndPower), seconds: 120).Drills[0];
        var moves = drill.Techniques.Select(technique => Catalog.Get(technique.TechniqueId)).ToImmutableArray();

        Assert.That(CallTiming.AtNominalPace(drill.PerformTime!.Value - CallTiming.Perform(moves, SkillLevel.Advanced, 5, memorised: false)),
            Is.EqualTo(TimeSpan.FromSeconds(3)));
    }

    [Test]
    public void HighIntensityIntervalCalls_StaySimple([Range(0, 29)] int seed)
    {
        var round = Round(Options(SportRuleset.KickboxingK1, SkillLevel.Advanced, seed, objective: WorkoutObjective.HighIntensityIntervalTraining), seconds: 30);
        var calls = round.Drills.Where(drill => drill.ExecutionMode == DrillExecutionMode.CalledCombination);

        Assert.That(calls, Is.Not.Empty);
        Assert.That(calls.Select(drill => drill.Techniques.Length), Has.All.LessThanOrEqualTo(3));
    }

    [Test]
    public void Round_ForConditioning_AddsAShortExerciseInEachFullMinute()
    {
        var round = Round(Options(SportRuleset.Boxing, SkillLevel.Intermediate, objective: WorkoutObjective.HighIntensityIntervalTraining));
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
        Assert.That(Round(Options(SportRuleset.Boxing, SkillLevel.Intermediate, objective: WorkoutObjective.HighIntensityIntervalTraining, conditioning: false)).Drills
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
                var round = Round(Options(SportRuleset.Boxing, skill, seed, objective: WorkoutObjective.AerobicConditioning), seconds: seconds);

                Assert.That(round.Drills.Count(d => d.ExecutionMode == DrillExecutionMode.Conditioning), Is.EqualTo(exercises), $"{skill}, seed {seed}");
            }
        }
    }

    [Test]
    public void Round_ForConditioning_ReservesCallsAcrossExerciseSlotsAndResetsRecall()
    {
        for (var seed = 0; seed < 20; seed++)
        {
            var round = Round(Options(SportRuleset.KickboxingK1, SkillLevel.Intermediate, seed, objective: WorkoutObjective.AerobicConditioning), seconds: 150);
            var calls = round.Drills.Where(drill => drill.ExecutionMode == DrillExecutionMode.CalledCombination && !drill.IsFinisher)
                .Where(drill => !IsStandaloneFrontKick(drill))
                .Select(drill => drill.Techniques.Select(technique => technique.TechniqueId).ToList()).ToList();
            var stages = calls.Aggregate(new List<(List<string> Call, int Repetitions)>(), (result, call) =>
            {
                if (result.Count > 0 && result[^1].Call.SequenceEqual(call))
                {
                    result[^1] = (result[^1].Call, result[^1].Repetitions + 1);
                }
                else
                {
                    result.Add((call, 1));
                }

                return result;
            });
            foreach (var (call, repetitions) in stages.SkipLast(1))
            {
                var (minimum, maximum) = call.Count switch
                {
                    <= 2 => (2, 2),
                    <= 4 => (3, 5),
                    _ => (2, 3),
                };
                Assert.That(repetitions, Is.InRange(minimum, maximum), $"seed {seed}: {string.Join(' ', call)}");
            }

            var previous = Array.Empty<string>();
            foreach (var drill in round.Drills)
            {
                if (drill.IsFinisher)
                {
                    continue;
                }

                if (drill.ExecutionMode == DrillExecutionMode.Conditioning)
                {
                    previous = [];
                    continue;
                }

                if (IsStandaloneFrontKick(drill))
                {
                    continue;
                }

                var ids = drill.Techniques.Select(technique => technique.TechniqueId).ToArray();
                var memorised = previous.SequenceEqual(ids);
                var definitions = ids.Select(Catalog.Get).ToList();
                Assert.That(drill.PerformTime, Is.EqualTo(CallTiming.Perform(definitions, SkillLevel.Intermediate, 5, memorised)),
                    $"seed {seed}: {string.Join(' ', ids)}, previous {string.Join(' ', previous)}");
                previous = ids;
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
