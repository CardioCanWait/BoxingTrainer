using Ccw.Sports.BoxingTrainer.Application.Features.CuratedCatalog.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.CuratedCatalog.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.CuratedCatalog.Services;
using Ccw.Sports.BoxingTrainer.Domain.Validation;
using Ccw.Sports.BoxingTrainer.Domain.Generation;
using Ccw.Sports.BoxingTrainer.Domain.Planning;
using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.CuratedCatalog;
using System.Text.Json;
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
    public void EveryPublishedWorkout_UsesFocusWireValuesSupportedByPreviouslyReleasedApps()
    {
        string[] legacyObjectiveWires =
        [
            "technique", "coordination", "speedAndExplosiveness", "power", "aerobicConditioning",
            "highIntensityConditioning", "fightOriented", "mixedConditioning",
        ];
        var catalog = PureCuratedCatalogJson.Deserialize(File.ReadAllBytes(Path.Combine(SampleRoot, "catalog.json")));
        foreach (var entry in catalog.Entries)
        {
            using var workout = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(SampleRoot, entry.Path)));
            var document = workout.RootElement.GetProperty("workout");
            AssertLegacyFocusWire(document, "objective", entry.Id, legacyObjectiveWires);
            if (document.TryGetProperty("warmUp", out var warmUp))
            {
                AssertLegacyBlockFocusWires(warmUp, $"{entry.Id}/warmUp", legacyObjectiveWires);
            }

            foreach (var round in document.GetProperty("rounds").EnumerateArray())
            {
                var location = $"{entry.Id}/{round.GetProperty("id").GetString()}";
                AssertLegacyBlockFocusWires(round, location, legacyObjectiveWires);
            }

            if (document.TryGetProperty("coolDown", out var coolDown))
            {
                AssertLegacyBlockFocusWires(coolDown, $"{entry.Id}/coolDown", legacyObjectiveWires);
            }
        }
    }

    private static void AssertLegacyBlockFocusWires(JsonElement block, string location, IReadOnlyCollection<string> legacyObjectiveWires)
    {
        AssertLegacyFocusWire(block, "focus", location, legacyObjectiveWires);
        foreach (var drill in block.GetProperty("drills").EnumerateArray())
        {
            AssertLegacyFocusWire(drill, "focus", $"{location}/{drill.GetProperty("id").GetString()}", legacyObjectiveWires);
        }
    }

    private static void AssertLegacyFocusWire(JsonElement element, string property, string location,
        IReadOnlyCollection<string> legacyObjectiveWires)
    {
        var wire = element.GetProperty(property).GetString();
        Assert.That(legacyObjectiveWires, Does.Contain(wire), $"{location}/{property} must remain readable by already released apps");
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
    public async Task ReplacementBoxingBeginner_RemainsAvailableOfflineAfterSync()
    {
        var source = SourceFromSample();
        var service = new CuratedCatalogService(source, new InMemoryCuratedCache());

        var sync = await service.Handle(new SyncCuratedCatalogCommand());
        source.Online = false;
        var offlineSync = await service.Handle(new SyncCuratedCatalogCommand());
        var workouts = await service.Handle(new GetCuratedWorkoutsQuery());
        var beginner = workouts.Single(workout => workout.Plan.Id == "boxing-beginner");

        Assert.Multiple(() =>
        {
            Assert.That(sync.Problems, Is.Empty);
            Assert.That(offlineSync.Outcome, Is.EqualTo(CuratedCatalogSyncOutcome.Offline));
            Assert.That(beginner.Version, Is.EqualTo(10));
            Assert.That(beginner.Plan.Rounds, Is.Not.Empty);
        });
    }

    [Test]
    public async Task EveryPublishedCall_PreservesLegacyOrCurrentSlotTiming()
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
    public async Task OwnerAuthoredProgressions_KeepTheirExactOrderedCallsAndRepetitions()
    {
        var service = new CuratedCatalogService(SourceFromSample(), new InMemoryCuratedCache());
        await service.Handle(new SyncCuratedCatalogCommand());
        var workouts = await service.Handle(new GetCuratedWorkoutsQuery());

        AssertOwnerScript(workouts.Single(workout => workout.Plan.Id == "kickboxing-bag-transition-progressions").Plan,
        [
            (["jab"], 2),
            (["jab", "cross"], 2),
            (["jab", "cross", "lead-body-hook"], 2),
            (["jab", "cross", "lead-body-hook", "rear-low-kick"], 3),
            (["jab", "cross", "lead-body-hook", "rear-low-kick", "cross"], 1),
            (["jab", "cross", "lead-body-hook", "rear-low-kick", "cross", "jab"], 2),
        ]);
        AssertOwnerScript(workouts.Single(workout => workout.Plan.Id == "kickboxing-bag-transition-progressions").Plan,
        [
            (["jab", "jab"], 2),
            (["jab", "jab", "lead-hook"], 3),
            (["jab", "jab", "lead-hook", "rear-low-kick"], 3),
            (["jab", "jab", "lead-hook", "rear-low-kick", "cross"], 2),
            (["jab", "jab", "lead-hook", "rear-low-kick", "cross", "lead-uppercut"], 2),
        ]);
        AssertOwnerScript(workouts.Single(workout => workout.Plan.Id == "muay-thai-bag-strike-transitions").Plan,
        [
            (["jab", "cross"], 3),
            (["jab", "cross", "lead-middle-kick"], 3),
            (["jab", "cross", "lead-middle-kick", "cross", "lead-hook"], 2),
            (["jab", "cross", "lead-middle-kick", "cross", "lead-hook", "rear-knee"], 2),
        ]);

        var overload = workouts.Single(workout => workout.Plan.Id == "kickboxing-four-level-overload").Plan;
        foreach (var round in overload.Rounds)
        {
            AssertCallRun(round.Drills, ["jab", "cross"], 2);
            AssertCallRun(round.Drills, ["jab", "cross", "lead-hook", "rear-low-kick"], 3);
            AssertCallRun(round.Drills, ["jab", "cross", "lead-hook", "rear-low-kick", "cross"], 3);
            AssertCallRun(round.Drills, ["jab", "cross", "lead-hook", "rear-low-kick", "cross", "lead-uppercut"], 3);
            AssertCallRun(round.Drills, ["jab", "cross", "lead-hook", "rear-low-kick", "cross", "lead-uppercut", "rear-high-kick"], 2);
            Assert.That(round.Drills.Any(drill => drill.Techniques.Select(technique => technique.TechniqueId)
                .SequenceEqual(["jab", "cross", "lead-hook"])), Is.False,
                $"{overload.Id}/{round.Id} follows the approved 2, 4, 5, 6, 7-strike ladder");
        }
    }

    private static void AssertOwnerScript(WorkoutPlan plan, (string[] Techniques, int Repetitions)[] expected)
    {
        var calls = plan.Rounds.SelectMany(round => round.Drills)
            .Where(drill => drill.ExecutionMode == DrillExecutionMode.CalledCombination)
            .Select(drill => drill.Techniques.Select(technique => technique.TechniqueId).ToArray())
            .ToArray();
        var expectedCalls = expected.SelectMany(stage => Enumerable.Repeat(stage.Techniques, stage.Repetitions)).ToArray();
        Assert.That(FindExactRun(calls, expectedCalls), Is.GreaterThanOrEqualTo(0),
            $"{plan.Id} contains the exact contiguous owner script with its authored repetitions");
    }

    private static void AssertCallRun(IReadOnlyList<DrillPlan> drills, string[] techniques, int repetitions)
    {
        var calls = drills.Where(drill => drill.ExecutionMode == DrillExecutionMode.CalledCombination)
            .Select(drill => drill.Techniques.Select(technique => technique.TechniqueId).ToArray()).ToArray();
        var expectedCalls = Enumerable.Repeat(techniques, repetitions).ToArray();
        Assert.That(FindExactRun(calls, expectedCalls), Is.GreaterThanOrEqualTo(0),
            $"Expected exactly {repetitions} contiguous calls of {string.Join(" → ", techniques)}");
    }

    private static int FindExactRun(IReadOnlyList<string[]> calls, IReadOnlyList<string[]> expected)
    {
        for (var candidate = 0; candidate + expected.Count <= calls.Count; candidate++)
        {
            var matches = true;
            for (var index = 0; index < expected.Count; index++)
            {
                if (!calls[candidate + index].SequenceEqual(expected[index]))
                {
                    matches = false;
                    break;
                }
            }

            if (matches)
            {
                return candidate;
            }
        }

        return -1;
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

    [Test]
    public async Task EveryPublishedWorkout_HasUtcGenerationTimeAndRealisticFrontKickPlacement()
    {
        var service = new CuratedCatalogService(SourceFromSample(), new InMemoryCuratedCache());
        await service.Handle(new SyncCuratedCatalogCommand());

        foreach (var workout in await service.Handle(new GetCuratedWorkoutsQuery()))
        {
            if (workout.Version > LegacyCatalogVersion(workout.Plan.Id))
            {
                Assert.That(workout.Plan.GeneratedAtUtc, Is.Not.Null, $"{workout.Plan.Id} generation timestamp");
                Assert.That(workout.Plan.GeneratedAtUtc!.Value.Offset, Is.EqualTo(TimeSpan.Zero), $"{workout.Plan.Id} UTC offset");
            }
            foreach (var drill in (new[] { workout.Plan.WarmUp }.Concat(workout.Plan.Rounds).Append(workout.Plan.CoolDown)
                         .Where(block => block is not null).SelectMany(block => block!.Drills)))
            {
                var techniques = drill.Techniques.Select(call => TechniqueCatalog.Default.Get(call.TechniqueId)).ToArray();
                for (var index = 0; index < techniques.Length; index++)
                {
                    if (techniques[index].IsFrontKick)
                    {
                        Assert.That(techniques.Take(index).Any(technique => technique.Category is TechniqueCategory.Punch or TechniqueCategory.Elbow or TechniqueCategory.Knee), Is.False,
                            $"{workout.Plan.Id}/{drill.Id} has a front kick after a close-range strike");
                    }
                }
            }
        }
    }

    private static int LegacyCatalogVersion(string workoutId) => workoutId switch
    {
        "boxing-aerobic" => 3,
        "boxing-bag-combination-progressions" => 4,
        "boxing-beginner" => 10,
        "boxing-hiit" => 6,
        "boxing-intermediate" => 11,
        "kickboxing-advanced" => 13,
        "kickboxing-bag-transition-progressions" => 4,
        "kickboxing-beginner" => 11,
        "kickboxing-hiit" => 7,
        "kickboxing-intermediate" => 10,
        "muay-thai-aerobic" => 2,
        "muay-thai-bag-strike-transitions" => 5,
        "muay-thai-beginner" => 10,
        "muay-thai-hiit" => 6,
        "muay-thai-intermediate" => 14,
        _ => 0,
    };

    private static void AssertWorkoutCallContract(WorkoutPlan plan)
    {
        foreach (var round in plan.Rounds)
        {
            string? previous = null;
            foreach (var drill in round.Drills)
            {
                if (drill.ExecutionMode != DrillExecutionMode.CalledCombination) { previous = null; continue; }
                AssertCanonicalMetadata(drill, plan.Id);
                previous = AssertPublishedCallContract(drill, round, plan.SkillLevel, previous, plan.Id);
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

    private static string AssertPublishedCallContract(DrillPlan drill, RoundPlan round, SkillLevel skill, string? previous, string workoutId)
    {
        var definitions = drill.Techniques.Select(call => TechniqueCatalog.Default.Get(call.TechniqueId)).ToArray();
        var signature = string.Join('|', drill.Techniques.Select(call => call.TechniqueId));
        var interruption = definitions.Length == 1 && definitions[0].IsFrontKick;
        var perform = CallTiming.Perform(definitions, skill, round.RelativeDifficulty, !interruption && (drill.IsFinisher || signature == previous));
        if (round.Focus == WorkoutObjective.SpeedAndPower && !drill.IsFinisher)
        {
            perform += TimeSpan.FromSeconds(3);
        }
        Assert.That(drill.Focus, Is.EqualTo(round.Focus), $"{workoutId}/{drill.Id} focus");
        Assert.That(drill.CommandInterval, Is.EqualTo(CallTiming.MovePause(skill)), $"{workoutId}/{drill.Id} command interval");
        Assert.That(drill.PerformTime, Is.EqualTo(perform), $"{workoutId}/{drill.Id} perform time");
        var legacySpeechMilliseconds = (400 * definitions.Length)
            + (CallTiming.AtNominalPace(CallTiming.MovePause(skill)).TotalMilliseconds * (definitions.Length - 1));
        var legacySpeech = TimeSpan.FromMilliseconds(Math.Round(legacySpeechMilliseconds / 100d, MidpointRounding.AwayFromZero) * 100d);
        var legacyDuration = drill.IsFinisher
            ? TimeSpan.FromSeconds(30)
            : legacySpeech + CallTiming.AtNominalPace(perform);
        var currentDuration = drill.IsFinisher
            ? TimeSpan.FromSeconds(30)
            : CallTiming.PlannedSpeech(definitions.Length) + CallTiming.AtNominalPace(perform);
        Assert.That(drill.Duration, Is.AnyOf(legacyDuration, currentDuration), $"{workoutId}/{drill.Id} keeps a valid authored slot time");
        return interruption ? previous ?? string.Empty : signature;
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
    public async Task SpeedAndPowerPlans_UseShortCombosAndPowerfulFinisherChoices()
    {
        var service = new CuratedCatalogService(SourceFromSample(), new InMemoryCuratedCache());
        await service.Handle(new SyncCuratedCatalogCommand());
        var workouts = await service.Handle(new GetCuratedWorkoutsQuery());
        foreach (var workout in workouts.Where(item => item.Plan.Objective == WorkoutObjective.SpeedAndPower))
        {
            foreach (var round in workout.Plan.Rounds)
            {
                var calls = round.Drills.Where(drill => drill.ExecutionMode == DrillExecutionMode.CalledCombination).ToArray();
                Assert.That(calls.All(drill => drill.Techniques.Length <= 4), Is.True, workout.Plan.Id);
                var finisher = calls.Single(drill => drill.IsFinisher);
                Assert.That(finisher.Techniques.Length, Is.InRange(2, 4), workout.Plan.Id);
                var final = TechniqueCatalog.Default.Get(finisher.Techniques[^1].TechniqueId);
                Assert.That(finisher.Techniques[^1].TechniqueId, Is.Not.EqualTo("jab"), workout.Plan.Id);
                Assert.That(final.Id, Is.Not.EqualTo("rear-high-kick").And.Not.EqualTo("lead-high-kick"), workout.Plan.Id);
            }
        }
    }

    [Test]
    public async Task EverySportHasAuthoredPlansInAllFourCanonicalFocuses()
    {
        var service = new CuratedCatalogService(SourceFromSample(), new InMemoryCuratedCache());
        await service.Handle(new SyncCuratedCatalogCommand());
        var workouts = await service.Handle(new GetCuratedWorkoutsQuery());
        foreach (var sport in Enum.GetValues<CombatSport>())
        {
            var objectives = workouts.Where(item => item.Plan.Sport == sport).Select(item => item.Plan.Objective).ToArray();
            Assert.That(objectives, Does.Contain(WorkoutFocusCatalog.All[0]), sport.ToString());
            foreach (var focus in WorkoutFocusCatalog.All.Skip(1))
            {
                Assert.That(objectives, Does.Contain(focus), $"{sport} needs at least one authored plan for {focus}.");
            }
        }
    }

    [Test]
    public async Task AerobicPlans_UseLongRoundsAndMediumComplexityCombos()
    {
        var service = new CuratedCatalogService(SourceFromSample(), new InMemoryCuratedCache());
        await service.Handle(new SyncCuratedCatalogCommand());
        var workouts = await service.Handle(new GetCuratedWorkoutsQuery());
        foreach (var workout in workouts.Where(item => item.Plan.Objective == WorkoutObjective.AerobicConditioning))
        {
            Assert.That(workout.Plan.Rounds, Has.Length.EqualTo(4), workout.Plan.Id);
            Assert.That(workout.Plan.Rounds.All(round => round.Duration == TimeSpan.FromMinutes(4)), Is.True, workout.Plan.Id);
            Assert.That(workout.Plan.Rounds.SelectMany(round => round.Drills)
                .Where(drill => drill.ExecutionMode == DrillExecutionMode.CalledCombination)
                .All(drill => drill.Techniques.Length <= 4), Is.True, workout.Plan.Id);
        }
    }

    [Test]
    public async Task HiitPlans_UseShortRoundsShortRestAndSimpleCombos()
    {
        var service = new CuratedCatalogService(SourceFromSample(), new InMemoryCuratedCache());
        await service.Handle(new SyncCuratedCatalogCommand());
        var workouts = await service.Handle(new GetCuratedWorkoutsQuery());
        foreach (var workout in workouts.Where(item => item.Plan.Objective == WorkoutObjective.HighIntensityIntervalTraining))
        {
            Assert.That(workout.Plan.Rounds, Has.Length.EqualTo(8), workout.Plan.Id);
            Assert.That(workout.Plan.Rounds.All(round => round.Duration == TimeSpan.FromMinutes(1)), Is.True, workout.Plan.Id);
            Assert.That(workout.Plan.Rounds.Take(workout.Plan.Rounds.Length - 1).All(round => round.RestAfter == TimeSpan.FromSeconds(30)), Is.True, workout.Plan.Id);
            Assert.That(workout.Plan.Rounds.SelectMany(round => round.Drills)
                .Where(drill => drill.ExecutionMode == DrillExecutionMode.CalledCombination)
                .All(drill => drill.Techniques.Length <= 3), Is.True, workout.Plan.Id);
        }
    }

    [Test]
    public async Task TechniquePlansUseProgressiveComboBuilding()
    {
        var service = new CuratedCatalogService(SourceFromSample(), new InMemoryCuratedCache());
        await service.Handle(new SyncCuratedCatalogCommand());
        var workouts = await service.Handle(new GetCuratedWorkoutsQuery());
        foreach (var workout in workouts.Where(item => item.Plan.Objective == WorkoutObjective.Technique))
        {
            var sequences = workout.Plan.Rounds.SelectMany(round => round.Drills)
                .Where(drill => drill.ExecutionMode == DrillExecutionMode.CalledCombination && !drill.IsFinisher)
                .Select(drill => drill.Techniques.Select(technique => technique.TechniqueId).ToArray()).ToArray();
            Assert.That(sequences.Any(shorter => sequences.Any(longer => longer.Length > shorter.Length && shorter.SequenceEqual(longer.Take(shorter.Length)))),
                Is.True, workout.Plan.Id);
        }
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
