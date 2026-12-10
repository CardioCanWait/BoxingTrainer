using Ccw.Sports.BoxingTrainer.Application.Features.CuratedCatalog.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.CuratedCatalog.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.CuratedCatalog.Services;
using Ccw.Sports.BoxingTrainer.Domain.Validation;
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
        var expected = new[] { "jab", "cross", "lead-hook", "rear-low-kick", "cross", "lead-uppercut", "rear-high-kick" };

        Assert.That(advanced.Plan.Rounds.SelectMany(round => round.Drills)
            .Any(drill => drill.Techniques.Select(technique => technique.TechniqueId).SequenceEqual(expected)), Is.True);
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
            new Dictionary<string, int>
            {
                ["jab"] = 2,
                ["jab|cross"] = 2,
                ["jab|cross|lead-body-hook"] = 2,
                ["jab|cross|lead-body-hook|rear-low-kick"] = 3,
                ["jab|cross|lead-body-hook|rear-low-kick|cross"] = 1,
                ["jab|cross|lead-body-hook|rear-low-kick|cross|jab"] = 2,
            },
            new Dictionary<string, int>
            {
                ["jab|jab"] = 2,
                ["jab|jab|lead-hook"] = 3,
                ["jab|jab|lead-hook|rear-low-kick"] = 3,
                ["jab|jab|lead-hook|rear-low-kick|cross"] = 2,
                ["jab|jab|lead-hook|rear-low-kick|cross|rear-uppercut"] = 2,
            },
            new Dictionary<string, int>
            {
                ["jab|cross"] = 3,
                ["jab|cross|rear-middle-kick"] = 3,
                ["jab|cross|rear-middle-kick|cross|lead-hook"] = 2,
                ["jab|cross|rear-middle-kick|cross|lead-hook|rear-knee"] = 2,
            },
        };

        for (var index = 0; index < expected.Length; index++)
        {
            var sequences = workout.Rounds[index].Drills
                .Where(drill => !drill.IsFinisher)
                .GroupBy(drill => string.Join('|', drill.Techniques.Select(technique => technique.TechniqueId)))
                .ToDictionary(group => group.Key, group => group.Count());
            Assert.That(sequences, Is.EquivalentTo(expected[index]), $"Round {index + 1} preserves each scripted repetition count.");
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
