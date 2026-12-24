using Ccw.Sports.BoxingTrainer.Application.Features.CuratedCatalog.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.CuratedCatalog.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.CuratedCatalog.Services;
using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.CuratedCatalog;
using System.Text.Json;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.CuratedCatalog;

/// <summary>
/// Contract between the BoxingTrainer-Data static site and this app. <c>PublishedSample</c> is a verbatim copy of the site content
/// (catalog.json, _headers, workouts/): when the data repository changes, refresh the copy and these tests show whether the app still
/// accepts everything the site publishes. Only integrity and playability are checked here: authored workouts are not held to the
/// coaching rules of generated ones.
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
            Assert.That(beginner.Version, Is.EqualTo(PureCuratedCatalogJson.Deserialize(SourceFromSample().Catalog!).Entries.Single(entry => entry.Id == "boxing-beginner").Version));
            Assert.That(beginner.Plan.Rounds, Is.Not.Empty);
        });
    }

    [Test]
    public async Task EveryPublishedMove_CarriesItsCatalogMetadata()
    {
        var service = new CuratedCatalogService(SourceFromSample(), new InMemoryCuratedCache());
        await service.Handle(new SyncCuratedCatalogCommand());
        foreach (var workout in await service.Handle(new GetCuratedWorkoutsQuery()))
        {
            foreach (var drill in workout.Plan.Rounds.SelectMany(round => round.Drills))
            {
                foreach (var actual in drill.Techniques)
                {
                    var expected = TechniqueCatalog.Default.Get(actual.TechniqueId);
                    var location = $"{workout.Plan.Id}/{drill.Id}";
                    Assert.That(actual.Category, Is.EqualTo(expected.Category), $"{location} category");
                    Assert.That(actual.Limb, Is.EqualTo(expected.Limb), $"{location} limb");
                    Assert.That(actual.TargetLevel, Is.EqualTo(expected.TargetLevel), $"{location} target");
                }
            }
        }
    }

    [Test]
    public async Task EveryPublishedTechniqueWorkout_RepeatsLongerCombinationsMore()
    {
        var service = new CuratedCatalogService(SourceFromSample(), new InMemoryCuratedCache());
        await service.Handle(new SyncCuratedCatalogCommand());
        var tooFew = new List<string>();
        foreach (var workout in (await service.Handle(new GetCuratedWorkoutsQuery())).Where(item => item.Plan.Objective == WorkoutObjective.Technique))
        {
            foreach (var round in workout.Plan.Rounds)
            {
                var drills = round.Drills.Where(drill => !drill.IsFinisher).ToArray();
                var start = 0;
                for (var index = 1; index <= drills.Length; index++)
                {
                    if (index < drills.Length && drills[index].Techniques.Select(move => move.TechniqueId)
                            .SequenceEqual(drills[start].Techniques.Select(move => move.TechniqueId)))
                    {
                        continue;
                    }

                    var required = drills[start].Techniques.Length switch { <= 2 => 3, 3 => 4, 4 => 5, _ => 6 };
                    if (index - start < required)
                    {
                        tooFew.Add($"{workout.Plan.Id}/{drills[start].Id}: {index - start} of {required}");
                    }

                    start = index;
                }
            }
        }

        Assert.That(tooFew, Is.Empty);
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
