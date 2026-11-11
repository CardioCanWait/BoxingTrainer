using Ccw.Boxing.BoxingTrainer.Application.Features.CuratedCatalog.Commands;
using Ccw.Boxing.BoxingTrainer.Application.Features.CuratedCatalog.Queries;
using Ccw.Boxing.BoxingTrainer.Application.Features.CuratedCatalog.Services;
using Ccw.Boxing.BoxingTrainer.Primitives.Features.CuratedCatalog;
using NUnit.Framework;

namespace Ccw.Boxing.BoxingTrainer.Tests.Unit.Features.CuratedCatalog;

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
        Assert.That(workouts, Has.All.Matches<Ccw.Boxing.BoxingTrainer.Domain.Workouts.CuratedWorkout>(w => !w.AllowsPersonalization && w.SupportsRuntimePacing));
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
