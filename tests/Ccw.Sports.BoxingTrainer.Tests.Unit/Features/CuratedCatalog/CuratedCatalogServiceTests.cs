using System.Text;
using Ccw.Sports.BoxingTrainer.Application.Features.CuratedCatalog.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.CuratedCatalog.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.CuratedCatalog.Services;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.CuratedCatalog;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Workouts;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.CuratedCatalog;

[TestFixture]
public sealed class CuratedCatalogServiceTests
{
    private FakeCatalogSource _source = null!;
    private InMemoryCuratedCache _cache = null!;
    private CuratedCatalogService _service = null!;

    [SetUp]
    public void SetUp()
    {
        _source = new FakeCatalogSource();
        _cache = new InMemoryCuratedCache();
        _service = new CuratedCatalogService(_source, _cache);
    }

    private static WorkoutPlan Plan(string id) => new(
        id, CombatSport.Boxing, "boxing-standard", WorkoutObjective.Technique, SkillLevel.Beginner, TrainingMode.Shadowboxing, 4,
        [WorkoutPlanFixtures.Round($"{id}-r", drills: WorkoutPlanFixtures.CalledDrill($"{id}-d"))]);

    /// <summary>Publishes (replaces) the remote catalog with the given workouts at the given catalog version.</summary>
    private void Publish(int catalogVersion, params (string Id, int Version, WorkoutPlan? Plan)[] workouts)
    {
        _source.Files.Clear();
        var entries = new List<CuratedCatalogEntry>();
        foreach (var (id, version, plan) in workouts)
        {
            var bytes = CuratedCatalogFixtures.WorkoutBytes(plan ?? Plan(id));
            var path = $"workouts/{id}-v{version}.json";
            _source.Files[path] = bytes;
            entries.Add(CuratedCatalogFixtures.EntryFor(bytes, id, version, path));
        }

        _source.Catalog = Encoding.UTF8.GetBytes(PureCuratedCatalogJson.Serialize(new CuratedCatalogManifest(catalogVersion, entries)));
    }

    private string KeyOf(string id) => _cache.Workouts.Keys.Single(k => k.StartsWith(id + "-v", StringComparison.Ordinal));

    private Task<CuratedCatalogSyncResult> Sync() => _service.Handle(new SyncCuratedCatalogCommand());

    private async Task<string[]> CachedIds() =>
        (await _service.Handle(new GetCuratedWorkoutsQuery())).Select(w => w.Plan.Id).ToArray();

    [Test]
    public async Task Sync_DownloadsNewWorkoutsAndServesThem()
    {
        Publish(1, ("a", 1, null), ("b", 1, null));

        var result = await Sync();

        Assert.That(result.Outcome, Is.EqualTo(CuratedCatalogSyncOutcome.Synced));
        Assert.That(result.Added, Is.EqualTo(2));
        Assert.That(await CachedIds(), Is.EqualTo(new[] { "a", "b" }));
    }

    [Test]
    public async Task Sync_DownloadsOnlyNewOrUpdatedWorkouts()
    {
        Publish(1, ("a", 1, null), ("b", 1, null));
        await Sync();
        _source.FetchedPaths.Clear();

        Publish(2, ("a", 1, null), ("b", 2, null), ("c", 1, null));
        var result = await Sync();

        Assert.That(_source.FetchedPaths, Is.EquivalentTo(new[] { "workouts/b-v2.json", "workouts/c-v1.json" }));
        Assert.That((result.Added, result.Updated, result.Removed), Is.EqualTo((1, 1, 0)));
        Assert.That((await _service.Handle(new GetCuratedWorkoutsQuery())).Single(w => w.Plan.Id == "b").Version, Is.EqualTo(2));
    }

    [Test]
    public async Task Sync_RemovesWorkoutsDroppedFromCatalog()
    {
        Publish(1, ("a", 1, null), ("b", 1, null));
        await Sync();

        Publish(2, ("a", 1, null));
        var result = await Sync();

        Assert.That(result.Removed, Is.EqualTo(1));
        Assert.That(_cache.Workouts.Keys.Select(k => k[..2]), Is.EqualTo(new[] { "a-" }));
        Assert.That(await CachedIds(), Is.EqualTo(new[] { "a" }));
    }

    [Test]
    public async Task Sync_EmptiedCatalog_RemovesCachedWorkouts()
    {
        Publish(1, ("a", 1, null), ("b", 1, null));
        await _service.Handle(new SyncCuratedCatalogCommand());
        Publish(2);

        var result = await _service.Handle(new SyncCuratedCatalogCommand());

        Assert.That(result.Removed, Is.EqualTo(2));
        Assert.That(await _service.Handle(new GetCuratedWorkoutsQuery()), Is.Empty);
        Assert.That(await _cache.ListWorkoutKeysAsync(), Is.Empty);
    }

    [Test]
    public async Task Sync_WhenOffline_KeepsCachedWorkoutsAvailable()
    {
        Publish(1, ("a", 1, null));
        await Sync();
        _source.Online = false;

        var result = await Sync();

        Assert.That(result.Outcome, Is.EqualTo(CuratedCatalogSyncOutcome.Offline));
        Assert.That(await CachedIds(), Is.EqualTo(new[] { "a" }));
    }

    [Test]
    public async Task Sync_WhenOfflineWithEmptyCache_ReturnsNoWorkoutsWithoutError()
    {
        _source.Online = false;

        Assert.That((await Sync()).Outcome, Is.EqualTo(CuratedCatalogSyncOutcome.Offline));
        Assert.That(await CachedIds(), Is.Empty);
    }

    [Test]
    public async Task Sync_RefusesTamperedWorkoutAndKeepsPreviousVersion()
    {
        Publish(1, ("a", 1, null));
        await Sync();
        Publish(2, ("a", 2, null));
        _source.Files["workouts/a-v2.json"][^3] ^= 0x01;

        var result = await Sync();

        Assert.That(result.Updated, Is.EqualTo(0));
        Assert.That(result.Problems, Has.Count.EqualTo(1));
        Assert.That((await _service.Handle(new GetCuratedWorkoutsQuery())).Single().Version, Is.EqualTo(1));
    }

    [Test]
    public async Task Sync_RefusesWorkoutWithUnsupportedTechniqueAndContinuesWithOthers()
    {
        Publish(1, ("w1", 1, CuratedCatalogFixtures.BoxingWorkoutWithKick()), ("good", 1, null));

        var result = await Sync();

        Assert.That(result.Added, Is.EqualTo(1));
        Assert.That(result.Problems.Single(), Does.Contain("not supported"));
        Assert.That(await CachedIds(), Is.EqualTo(new[] { "good" }));
    }

    [Test]
    public async Task Sync_WhenWorkoutDownloadFails_ReportsProblemAndRetriesNextTime()
    {
        Publish(1, ("a", 1, null));
        _source.Files.Clear();

        var first = await Sync();
        Publish(1, ("a", 1, null));
        var second = await Sync();

        Assert.That(first.Problems.Single(), Does.Contain("download failed"));
        Assert.That(second.Added, Is.EqualTo(1));
    }

    [Test]
    public async Task Sync_RejectsMalformedCatalogAndLeavesCacheUntouched()
    {
        Publish(1, ("a", 1, null));
        await Sync();
        _source.Catalog = Encoding.UTF8.GetBytes("<html>captive portal</html>");

        var result = await Sync();

        Assert.That(result.Outcome, Is.EqualTo(CuratedCatalogSyncOutcome.CatalogRejected));
        Assert.That(await CachedIds(), Is.EqualTo(new[] { "a" }));
    }

    [Test]
    public async Task Sync_IgnoresCatalogOlderThanCachedOne()
    {
        Publish(5, ("a", 1, null), ("b", 1, null));
        await Sync();

        Publish(4, ("a", 1, null));
        var result = await Sync();

        Assert.That(result.Outcome, Is.EqualTo(CuratedCatalogSyncOutcome.StaleCatalogIgnored));
        Assert.That(await CachedIds(), Is.EqualTo(new[] { "a", "b" }));
    }

    [Test]
    public async Task Sync_RepairsCachedWorkoutThatWentMissing()
    {
        Publish(1, ("a", 1, null));
        await Sync();
        _cache.Workouts.Remove(KeyOf("a"));

        var result = await Sync();

        Assert.That(result.Updated, Is.EqualTo(1));
        Assert.That(await CachedIds(), Is.EqualTo(new[] { "a" }));
    }

    [Test]
    public async Task Sync_WhenCacheWritesFail_ReportsProblemsWithoutThrowing()
    {
        Publish(1, ("a", 1, null));
        _cache.FailWrites = true;

        var result = await Sync();

        Assert.That(result.Added, Is.EqualTo(0));
        Assert.That(result.Problems, Is.Not.Empty);
        Assert.That(await CachedIds(), Is.Empty);
    }

    [Test]
    public async Task Query_SkipsCorruptCachedFileAndCorruptIndex()
    {
        Publish(1, ("a", 1, null), ("b", 1, null));
        await Sync();
        _cache.Workouts[KeyOf("a")] = [1, 2, 3];

        Assert.That(await CachedIds(), Is.EqualTo(new[] { "b" }));

        _cache.Index = [0xFF];
        Assert.That(await CachedIds(), Is.Empty);
    }

    [Test]
    public void Sync_HonoursCancellation()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        Assert.CatchAsync<OperationCanceledException>(() => _service.Handle(new SyncCuratedCatalogCommand(), cts.Token));
    }

    [Test]
    public async Task Sync_WhenIndexWriteFailsAfterUpdate_PreviousVersionStaysReadable()
    {
        Publish(1, ("a", 1, null));
        await Sync();
        Publish(2, ("a", 2, null));
        _cache.FailIndexWrites = true;

        var result = await Sync();

        Assert.That(result.Outcome, Is.EqualTo(CuratedCatalogSyncOutcome.CacheWriteFailed));
        Assert.That((await _service.Handle(new GetCuratedWorkoutsQuery())).Single().Version, Is.EqualTo(1));
    }

    [Test]
    public async Task Sync_WhenIndexWriteFailsAfterRemoval_DroppedWorkoutStaysReadable()
    {
        Publish(1, ("a", 1, null), ("b", 1, null));
        await Sync();
        Publish(2, ("a", 1, null));
        _cache.FailIndexWrites = true;

        await Sync();

        Assert.That(await CachedIds(), Is.EqualTo(new[] { "a", "b" }));
    }

    [Test]
    public async Task Sync_WhenCancelledBeforeIndexCommit_PreviousVersionStaysReadable()
    {
        Publish(1, ("a", 1, null));
        await Sync();
        Publish(2, ("a", 2, null));
        using var cts = new CancellationTokenSource();
        _cache.BeforeIndexWrite = cts.Cancel;

        Assert.CatchAsync<OperationCanceledException>(() => _service.Handle(new SyncCuratedCatalogCommand(), cts.Token));

        _cache.BeforeIndexWrite = null;
        Assert.That((await _service.Handle(new GetCuratedWorkoutsQuery())).Single().Version, Is.EqualTo(1));
    }

    [Test]
    public async Task Sync_DeletesSupersededAndOrphanedFilesAfterCommit()
    {
        Publish(1, ("a", 1, null));
        await Sync();
        _cache.Workouts["orphan-v1-0123456789abcdef"] = [1];
        Publish(2, ("a", 2, null));

        await Sync();

        Assert.That(_cache.Workouts.Keys.Single(), Does.StartWith("a-v2-"));
    }
}
