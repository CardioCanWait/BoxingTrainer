using Ccw.Sports.BoxingTrainer.Application.Features.CuratedCatalog.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.CuratedCatalog.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.CuratedCatalog.Services;
using Ccw.Sports.BoxingTrainer.Domain.Validation;
using Ccw.Sports.BoxingTrainer.Domain.Generation;
using Ccw.Sports.BoxingTrainer.Domain.Planning;
using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.CuratedCatalog;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.CuratedCatalog;

/// <summary>
/// Contract between the BoxingTrainer-Data static site and this app. <c>PublishedSample</c> is a verbatim copy of the site content
/// (catalog.json, _headers, workouts/): when the data repository changes, refresh the copy and these tests show whether the app still
/// accepts everything the site publishes.
/// </summary>
[TestFixture]
public sealed class BoxingTrainerDataContractTests
{
    private static readonly string SampleRoot = Path.Combine(AppContext.BaseDirectory, "Features", "CuratedCatalog", "PublishedSample");

    private static FakeCatalogSource SourceFromSample()
    {
        var source = new FakeCatalogSource { Catalog = File.ReadAllBytes(Path.Combine(SampleRoot, "catalog.json")) };
        foreach (var file in Directory.GetFiles(Path.Combine(SampleRoot, "workouts")))
        {
            source.Files["workouts/" + Path.GetFileName(file)] = File.ReadAllBytes(file);
        }

        return source;
    }

    [Test]
    public void PublishedCatalog_IsReadableAndPointsAtExistingFiles()
    {
        var catalog = PureCuratedCatalogJson.Deserialize(File.ReadAllBytes(Path.Combine(SampleRoot, "catalog.json")));

        Assert.That(catalog.CatalogVersion, Is.GreaterThanOrEqualTo(1));
        Assert.That(catalog.Entries, Is.Not.Empty);
        Assert.That(catalog.Entries.Select(e => Path.Combine(SampleRoot, e.Path)), Has.All.Matches<string>(File.Exists));
    }

    [Test]
    public async Task EveryPublishedWorkout_PassesIntegrityValidationAndSyncWithoutProblems()
    {
        var cache = new InMemoryCuratedCache();
        var service = new CuratedCatalogService(SourceFromSample(), cache);

        var result = await service.Handle(new SyncCuratedCatalogCommand());
        var workouts = await service.Handle(new GetCuratedWorkoutsQuery());

        Assert.That(result.Problems, Is.Empty);
        Assert.That(workouts, Has.Count.EqualTo(PureCuratedCatalogJson.Deserialize(SourceFromSample().Catalog!).Entries.Length));
    }

    [Test]
    public async Task EveryPublishedCall_UsesCanonicalTechniqueMetadataAndTiming()
    {
        var service = new CuratedCatalogService(SourceFromSample(), new InMemoryCuratedCache());
        await service.Handle(new SyncCuratedCatalogCommand());
        foreach (var workout in await service.Handle(new GetCuratedWorkoutsQuery()))
        {
            AssertWorkoutCallContract(workout.Plan);
        }
    }

    [Test]
    public async Task EveryPublishedRoundFinisher_RepeatsAShortStagePracticedInThatRound()
    {
        var service = new CuratedCatalogService(SourceFromSample(), new InMemoryCuratedCache());
        await service.Handle(new SyncCuratedCatalogCommand());
        foreach (var workout in await service.Handle(new GetCuratedWorkoutsQuery()))
        {
            foreach (var round in workout.Plan.Rounds)
            {
                var calls = round.Drills.Where(drill => drill.ExecutionMode == DrillExecutionMode.CalledCombination).ToArray();
                var finishers = calls.Where(drill => drill.IsFinisher).ToArray();
                Assert.That(finishers, Has.Length.EqualTo(1), $"{workout.Plan.Id}/{round.Id} has one finisher");

                var finisherIds = finishers[0].Techniques.Select(technique => technique.TechniqueId).ToArray();
                Assert.That(finisherIds.Length, Is.InRange(2, 3), $"{workout.Plan.Id}/{round.Id} finisher length");
                Assert.That(calls.Where(drill => !drill.IsFinisher).Any(drill =>
                    drill.Techniques.Select(technique => technique.TechniqueId).SequenceEqual(finisherIds)), Is.True,
                    $"{workout.Plan.Id}/{round.Id} finisher is a stage the athlete practiced");
            }
        }
    }

    [Test]
    public async Task EveryPublishedWorkout_HasCurrentGeneratorVersionAndCalmBlocksWithoutIdleWarnings()
    {
        var service = new CuratedCatalogService(SourceFromSample(), new InMemoryCuratedCache());
        await service.Handle(new SyncCuratedCatalogCommand());
        var validator = new WorkoutValidator();
        foreach (var workout in await service.Handle(new GetCuratedWorkoutsQuery()))
        {
            Assert.That(workout.Plan.GeneratorVersion, Is.EqualTo(WorkoutPlanner.GeneratorVersionTag),
                $"{workout.Plan.Id} generator version");
            Assert.That(workout.Plan.WarmUp, Is.Not.Null, $"{workout.Plan.Id} warm-up");
            Assert.That(workout.Plan.CoolDown, Is.Not.Null, $"{workout.Plan.Id} cool-down");

            var calmIdleWarnings = validator.Validate(workout.Plan).Issues.Where(issue =>
                issue.Code == WorkoutIssueCode.IdleRoundTime && issue.Location is "warm-up" or "cool-down");
            Assert.That(calmIdleWarnings, Is.Empty, $"{workout.Plan.Id} calm blocks fit their planned durations");
        }
    }

    private static void AssertWorkoutCallContract(WorkoutPlan plan)
    {
        foreach (var round in plan.Rounds)
        {
            string? previous = null;
            foreach (var drill in round.Drills)
            {
                if (drill.ExecutionMode != DrillExecutionMode.CalledCombination) { previous = null; continue; }
                AssertCanonicalMetadata(drill, plan.Id);
                previous = AssertCanonicalTiming(drill, round, plan.SkillLevel, previous, plan.Id);
            }
        }
    }

    private static void AssertCanonicalMetadata(DrillPlan drill, string workoutId)
    {
        for (var index = 0; index < drill.Techniques.Length; index++)
        {
            var actual = drill.Techniques[index];
            var expected = TechniqueCatalog.Default.Get(actual.TechniqueId);
            Assert.That(actual.Category, Is.EqualTo(expected.Category), $"{workoutId}/{drill.Id} category");
            Assert.That(actual.Limb, Is.EqualTo(expected.Limb), $"{workoutId}/{drill.Id} limb");
            Assert.That(actual.TargetLevel, Is.EqualTo(expected.TargetLevel), $"{workoutId}/{drill.Id} target");
        }
    }

    private static string AssertCanonicalTiming(DrillPlan drill, RoundPlan round, SkillLevel skill, string? previous, string workoutId)
    {
        var definitions = drill.Techniques.Select(call => TechniqueCatalog.Default.Get(call.TechniqueId)).ToArray();
        var signature = string.Join('|', drill.Techniques.Select(call => call.TechniqueId));
        var perform = CallTiming.Perform(definitions, skill, round.RelativeDifficulty, drill.IsFinisher || signature == previous);
        Assert.That(drill.Focus, Is.EqualTo(round.Focus), $"{workoutId}/{drill.Id} focus");
        Assert.That(drill.CommandInterval, Is.EqualTo(CallTiming.MovePause(skill)), $"{workoutId}/{drill.Id} command interval");
        Assert.That(drill.PerformTime, Is.EqualTo(perform), $"{workoutId}/{drill.Id} perform time");
        var duration = drill.IsFinisher
            ? TimeSpan.FromSeconds(30)
            : CallTiming.PlannedSpeech(definitions.Length, skill) + CallTiming.AtNominalPace(perform);
        Assert.That(drill.Duration, Is.EqualTo(duration), $"{workoutId}/{drill.Id} planned slot");
        return signature;
    }

    [Test]
    public async Task PublishedCombinationSequences_RespectTheirSportSkillAndTransitionRules()
    {
        var service = new CuratedCatalogService(SourceFromSample(), new InMemoryCuratedCache());
        await service.Handle(new SyncCuratedCatalogCommand());
        var workouts = await service.Handle(new GetCuratedWorkoutsQuery());
        var validator = new WorkoutValidator();

        foreach (var workout in workouts)
        {
            var report = validator.Validate(workout.Plan);
            Assert.That(report.IsValid, Is.True,
                $"{workout.Plan.Id}: {string.Join("; ", report.Issues.Where(issue => issue.Severity == WorkoutIssueSeverity.Error).Select(issue => $"{issue.Location}: {issue.Message}"))}");
        }
    }

    [Test]
    public async Task AdvancedKickboxingWorkout_KeepsTheCompleteFourLevelOverload()
    {
        var service = new CuratedCatalogService(SourceFromSample(), new InMemoryCuratedCache());
        await service.Handle(new SyncCuratedCatalogCommand());
        var workouts = await service.Handle(new GetCuratedWorkoutsQuery());
        var advanced = workouts.Single(workout => workout.Plan.Id == "kickboxing-advanced");
        var stages = new[]
        {
            (new[] { "jab", "cross" }, 2),
            (new[] { "jab", "cross", "lead-hook", "rear-low-kick" }, 3),
            (new[] { "jab", "cross", "lead-hook", "rear-low-kick", "cross" }, 2),
            (new[] { "jab", "cross", "lead-hook", "rear-low-kick", "cross", "lead-uppercut" }, 2),
            (new[] { "jab", "cross", "lead-hook", "rear-low-kick", "cross", "lead-uppercut", "rear-high-kick" }, 2),
        };
        var expected = stages.SelectMany(stage => Enumerable.Repeat(string.Join('|', stage.Item1), stage.Item2)).ToArray();
        var actual = advanced.Plan.Rounds[0].Drills
            .Where(drill => !drill.IsFinisher && drill.ExecutionMode == DrillExecutionMode.CalledCombination)
            .Select(drill => string.Join('|', drill.Techniques.Select(technique => technique.TechniqueId)))
            .ToArray();

        Assert.That(actual, Is.EqualTo(expected), "the overload grows through five ordered stages with the authored repetitions");
    }

    [Test]
    public async Task KickboxingProgressionRounds_PreserveOwnerSuppliedLineRepetitions()
    {
        var service = new CuratedCatalogService(SourceFromSample(), new InMemoryCuratedCache());
        await service.Handle(new SyncCuratedCatalogCommand());
        var workouts = await service.Handle(new GetCuratedWorkoutsQuery());
        var workout = workouts.Single(item => item.Plan.Id == "kickboxing-intermediate").Plan;
        var expected = new[]
        {
            new (string Sequence, int Repetitions)[]
            {
                ("jab", 2), ("jab|cross", 2), ("jab|cross|lead-body-hook", 2),
                ("jab|cross|lead-body-hook|rear-low-kick", 3),
                ("jab|cross|lead-body-hook|rear-low-kick|cross", 1),
                ("jab|cross|lead-body-hook|rear-low-kick|cross|jab", 2),
            },
            new (string Sequence, int Repetitions)[]
            {
                ("jab|jab", 2), ("jab|jab|lead-hook", 3),
                ("jab|jab|lead-hook|rear-low-kick", 3),
                ("jab|jab|lead-hook|rear-low-kick|cross", 2),
                ("jab|jab|lead-hook|rear-low-kick|cross|lead-uppercut", 2),
            },
            new (string Sequence, int Repetitions)[]
            {
                ("jab|cross", 3), ("jab|cross|rear-middle-kick", 3),
                ("jab|cross|rear-middle-kick|cross|lead-hook", 2),
                ("jab|cross|rear-middle-kick|cross|lead-hook|rear-knee", 2),
            },
            new (string Sequence, int Repetitions)[]
            {
                ("jab|switch-kick", 2), ("jab|switch-kick|cross", 3),
                ("jab|switch-kick|cross|lead-hook", 2),
                ("jab|switch-kick|cross|lead-hook|rear-middle-kick", 2),
            },
        };

        for (var index = 0; index < expected.Length; index++)
        {
            var actual = workout.Rounds[index].Drills
                .Where(drill => !drill.IsFinisher)
                .Select(drill => string.Join('|', drill.Techniques.Select(technique => technique.TechniqueId)))
                .ToArray();
            var expectedCalls = expected[index].SelectMany(stage => Enumerable.Repeat(stage.Sequence, stage.Repetitions)).ToArray();
            Assert.That(actual, Is.EqualTo(expectedCalls), $"Round {index + 1} preserves script order and each repeated line.");
        }
    }

    [Test]
    public async Task KickboxingBeginner_BodyToHeadLadderIncludesItsFinalCross()
    {
        var service = new CuratedCatalogService(SourceFromSample(), new InMemoryCuratedCache());
        await service.Handle(new SyncCuratedCatalogCommand());
        var workouts = await service.Handle(new GetCuratedWorkoutsQuery());
        var round = workouts.Single(item => item.Plan.Id == "kickboxing-beginner").Plan.Rounds[2];
        var actual = round.Drills.Where(drill => !drill.IsFinisher)
            .Select(drill => string.Join('|', drill.Techniques.Select(technique => technique.TechniqueId))).ToArray();
        var expected = new[]
        {
            "jab|body-cross", "jab|body-cross",
            "jab|body-cross|lead-hook", "jab|body-cross|lead-hook", "jab|body-cross|lead-hook",
            "jab|body-cross|lead-hook|rear-uppercut", "jab|body-cross|lead-hook|rear-uppercut", "jab|body-cross|lead-hook|rear-uppercut",
            "jab|body-cross|lead-hook|rear-uppercut|lead-hook",
            "jab|body-cross|lead-hook|rear-uppercut|lead-hook",
            "jab|body-cross|lead-hook|rear-uppercut|lead-hook|cross",
        };

        Assert.That(actual, Is.EqualTo(expected));
    }

    [Test]
    public async Task KickboxingAdvanced_BodyToHeadLadderIncludesItsFinalCross()
    {
        var service = new CuratedCatalogService(SourceFromSample(), new InMemoryCuratedCache());
        await service.Handle(new SyncCuratedCatalogCommand());
        var workouts = await service.Handle(new GetCuratedWorkoutsQuery());
        var round = workouts.Single(item => item.Plan.Id == "kickboxing-advanced").Plan.Rounds[3];
        var actual = round.Drills.Where(drill => !drill.IsFinisher)
            .Select(drill => string.Join('|', drill.Techniques.Select(technique => technique.TechniqueId))).ToArray();
        var expectedPrefix = new[]
        {
            "jab|body-cross", "jab|body-cross",
            "jab|body-cross|lead-hook|rear-uppercut", "jab|body-cross|lead-hook|rear-uppercut", "jab|body-cross|lead-hook|rear-uppercut",
            "jab|body-cross|lead-hook|rear-uppercut|lead-hook", "jab|body-cross|lead-hook|rear-uppercut|lead-hook",
            "jab|body-cross|lead-hook|rear-uppercut|lead-hook|cross", "jab|body-cross|lead-hook|rear-uppercut|lead-hook|cross",
        };

        Assert.That(actual.Take(expectedPrefix.Length), Is.EqualTo(expectedPrefix));
    }

    [Test]
    public async Task MuayThaiIntermediate_DoesNotReplaceUnsupportedFeintsOrSpinningStrikes()
    {
        var service = new CuratedCatalogService(SourceFromSample(), new InMemoryCuratedCache());
        await service.Handle(new SyncCuratedCatalogCommand());
        var workouts = await service.Handle(new GetCuratedWorkoutsQuery());
        var workout = workouts.Single(item => item.Plan.Id == "muay-thai-intermediate").Plan;
        var calls = workout.Rounds.SelectMany(round => round.Drills)
            .Where(drill => !drill.IsFinisher)
            .Select(drill => drill.Techniques.Select(technique => technique.TechniqueId).ToArray())
            .ToArray();
        var rangeBuild = new[]
        {
            new[] { "jab", "cross" }, new[] { "jab", "cross" },
            new[] { "jab", "cross", "lead-hook", "rear-low-kick" },
            new[] { "jab", "cross", "lead-hook", "rear-low-kick" },
            new[] { "jab", "cross", "lead-hook", "rear-low-kick" },
            new[] { "jab", "cross", "lead-hook", "rear-low-kick", "step-forward", "lead-elbow" },
            new[] { "jab", "cross", "lead-hook", "rear-low-kick", "step-forward", "lead-elbow" },
            new[] { "jab", "cross", "lead-hook", "rear-low-kick", "step-forward", "lead-elbow", "rear-knee" },
            new[] { "jab", "cross", "lead-hook", "rear-low-kick", "step-forward", "lead-elbow", "rear-knee" },
            new[] { "jab", "cross", "lead-hook", "rear-low-kick", "step-forward", "lead-elbow", "rear-knee", "step-back", "switch-kick" },
            new[] { "jab", "cross", "lead-hook", "rear-low-kick", "step-forward", "lead-elbow", "rear-knee", "step-back", "switch-kick" },
        };

        Assert.That(calls.Any(call => call.SequenceEqual(new[] { "jab", "cross", "lead-hook", "rear-low-kick", "pivot", "rear-elbow" })), Is.False);
        Assert.That(calls.Any(call => call.SequenceEqual(new[] { "jab", "cross", "jab", "lead-teep", "step-forward", "rear-knee" })), Is.False);
        var actualRangeBuild = workout.Rounds[1].Drills.Where(drill => !drill.IsFinisher)
            .Select(drill => drill.Techniques.Select(technique => technique.TechniqueId).ToArray()).ToArray();
        Assert.That(actualRangeBuild, Is.EqualTo(rangeBuild), "range-changing footwork stays in the source progression with intermediate stages");

        var roundFour = workout.Rounds[3].Drills.Where(drill => !drill.IsFinisher)
            .Select(drill => string.Join('|', drill.Techniques.Select(technique => technique.TechniqueId))).ToArray();
        var expectedRoundFour = new[]
        {
            "jab|body-cross", "jab|body-cross",
            "jab|body-cross|lead-elbow|rear-elbow", "jab|body-cross|lead-elbow|rear-elbow", "jab|body-cross|lead-elbow|rear-elbow",
            "jab|body-cross|lead-elbow|rear-elbow|lead-knee|rear-knee", "jab|body-cross|lead-elbow|rear-elbow|lead-knee|rear-knee",
            "jab|lead-hook", "jab|lead-hook",
            "jab|lead-hook|lead-elbow", "jab|lead-hook|lead-elbow", "jab|lead-hook|lead-elbow",
            "jab|lead-hook|lead-elbow|rear-elbow", "jab|lead-hook|lead-elbow|rear-elbow",
            "jab|lead-hook|lead-elbow|rear-elbow|lead-knee", "jab|lead-hook|lead-elbow|rear-elbow|lead-knee",
        };
        Assert.That(roundFour, Is.EqualTo(expectedRoundFour), "the repaired round contains two ordered Muay Thai source progressions without orphan calls");
    }

    [Test]
    public void Headers_AllowCrossOriginReadsAndCacheWorkoutFilesAsImmutable()
    {
        var headers = File.ReadAllText(Path.Combine(SampleRoot, "_headers"));

        Assert.That(headers, Does.Contain("Access-Control-Allow-Origin: *"));
        Assert.That(headers, Does.Contain("/workouts/*"));
        Assert.That(headers, Does.Contain("immutable"));
    }
}
