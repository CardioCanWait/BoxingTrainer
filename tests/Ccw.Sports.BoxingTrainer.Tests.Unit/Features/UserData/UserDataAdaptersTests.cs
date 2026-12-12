using Ccw.Sports.BoxingTrainer.Adapters.Driven.Features.UserData.Infrastructure;
using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Application.Features.Favorites.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Favorites.Services;
using Ccw.Sports.BoxingTrainer.Primitives.Features.UserData;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Workouts;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.UserData;

/// <summary>Integration tests of the file-backed adapters against a real temporary folder: round trips, persistence across instances, atomic writes, schema-version and corruption handling.</summary>
[TestFixture]
public sealed class UserDataAdaptersTests
{
    private string _dir = null!;
    private UserDataStorageLocation _location = null!;

    [SetUp]
    public void SetUp()
    {
        _dir = Path.Combine(Path.GetTempPath(), "bxt8-" + Guid.NewGuid().ToString("N"), "user-data");
        _location = new UserDataStorageLocation(_dir);
    }

    [TearDown]
    public void TearDown()
    {
        var root = Directory.GetParent(_dir)!.FullName;
        if (Directory.Exists(root))
        {
            Directory.Delete(root, recursive: true);
        }
    }

    // ---- preferences ----

    [Test]
    public async Task Preferences_MissingFile_LoadsNullAndCreatesNothing()
    {
        Assert.That(await new UserPreferencesAdapter(_location).LoadAsync(), Is.Null);
        Assert.That(Directory.Exists(_dir), Is.False);
    }

    [Test]
    public async Task Preferences_SaveThenLoad_SurvivesANewInstance()
    {
        await new UserPreferencesAdapter(_location).SaveAsync(UserDataFixtures.Preferences());

        Assert.That(await new UserPreferencesAdapter(_location).LoadAsync(), Is.EqualTo(UserDataFixtures.Preferences()));
    }

    [Test]
    public async Task Preferences_SaveReplacesPreviousValue_AndLeavesNoTempFile()
    {
        var adapter = new UserPreferencesAdapter(_location);
        await adapter.SaveAsync(UserDataFixtures.Preferences());
        var changed = new UserPreferences([CombatSport.Kickboxing], TrainingMode.HeavyBag, ["wraps"]);
        await adapter.SaveAsync(changed);

        Assert.That(await adapter.LoadAsync(), Is.EqualTo(changed));
        Assert.That(Directory.GetFiles(_dir), Is.EqualTo(new[] { Path.Combine(_dir, UserPreferencesAdapter.FileName) }));
    }

    [Test]
    public async Task Preferences_ReadsStoredGoldenV1File()
    {
        Directory.CreateDirectory(_dir);
        await File.WriteAllTextAsync(Path.Combine(_dir, UserPreferencesAdapter.FileName),
            """{ "schemaVersion": 1, "preferences": { "sport": "muayThai", "trainingMode": "shadowboxing", "equipment": ["bag","gloves"], "excludedTechniqueIds": ["elbow-strike","knee-strike"] } }""");

        Assert.That(await new UserPreferencesAdapter(_location).LoadAsync(), Is.EqualTo(UserDataFixtures.Preferences()));
    }

    [Test]
    public async Task Preferences_FileOfNewerSchema_IsReportedAndNeverOverwritten()
    {
        const string newer = """{ "schemaVersion": 2, "preferences": { "somethingNew": true } }""";
        var path = Path.Combine(_dir, UserPreferencesAdapter.FileName);
        Directory.CreateDirectory(_dir);
        await File.WriteAllTextAsync(path, newer);
        var adapter = new UserPreferencesAdapter(_location);

        Assert.That((await AssertThrowsAsync(() => adapter.LoadAsync())).Error, Is.EqualTo(UserDataStoreError.UnsupportedSchemaVersion));
        Assert.That((await AssertThrowsAsync(() => adapter.SaveAsync(UserDataFixtures.Preferences()))).Error, Is.EqualTo(UserDataStoreError.UnsupportedSchemaVersion));
        Assert.That(await File.ReadAllTextAsync(path), Is.EqualTo(newer));
    }

    [Test]
    public async Task Preferences_CorruptFile_FailsToLoad_ButSaveQuarantinesItAndRecovers()
    {
        const string garbage = "{ definitely not json";
        var path = Path.Combine(_dir, UserPreferencesAdapter.FileName);
        Directory.CreateDirectory(_dir);
        await File.WriteAllTextAsync(path, garbage);
        var adapter = new UserPreferencesAdapter(_location);

        Assert.That((await AssertThrowsAsync(() => adapter.LoadAsync())).Error, Is.EqualTo(UserDataStoreError.Malformed));
        Assert.That(await File.ReadAllTextAsync(path), Is.EqualTo(garbage), "a failed read must not modify the file");

        await adapter.SaveAsync(UserDataFixtures.Preferences());

        Assert.That(await adapter.LoadAsync(), Is.EqualTo(UserDataFixtures.Preferences()));
        Assert.That(await File.ReadAllTextAsync(path + ".corrupt"), Is.EqualTo(garbage));
    }

    // ---- history ----

    [Test]
    public async Task History_MissingFile_ListsEmpty()
    {
        Assert.That(await new WorkoutHistoryAdapter(_location).ListAsync(), Is.Empty);
    }

    [Test]
    public async Task History_AppendKeepsNewestFirst_AndSurvivesANewInstance()
    {
        var adapter = new WorkoutHistoryAdapter(_location);
        await adapter.AppendAsync(UserDataFixtures.History("old", UserDataFixtures.Noon.AddDays(-2)));
        await adapter.AppendAsync(UserDataFixtures.History("new", UserDataFixtures.Noon));
        await adapter.AppendAsync(UserDataFixtures.History("mid", UserDataFixtures.Noon.AddDays(-1), WorkoutCompletionStatus.EndedEarly));

        var reloaded = await new WorkoutHistoryAdapter(_location).ListAsync();

        Assert.That(reloaded.Select(e => e.Id), Is.EqualTo(new[] { "new", "mid", "old" }));
        Assert.That(reloaded[1], Is.EqualTo(UserDataFixtures.History("mid", UserDataFixtures.Noon.AddDays(-1), WorkoutCompletionStatus.EndedEarly)));
    }

    [Test]
    public async Task History_OverOneHundredPlansRemainStored_AndTheOldestCanBeFavorited()
    {
        var plan = WorkoutPlanFixtures.CalledWorkout();
        var history = new WorkoutHistoryAdapter(_location);
        for (var index = 0; index < 102; index++)
        {
            await history.AppendAsync(new WorkoutHistoryEntry($"h{index:000}", UserDataFixtures.Noon.AddMinutes(index), plan.Sport, plan.Objective,
                TimeSpan.FromMinutes(1), WorkoutCompletionStatus.Completed, workoutPlanId: plan.Id, plan: plan));
        }

        var oldest = (await new WorkoutHistoryAdapter(_location).ListAsync()).Last();
        var favorites = new FavoriteWorkoutsAdapter(_location);
        var saved = new FavoriteWorkout("oldest-plan", UserDataFixtures.Noon, oldest.Plan!);
        await favorites.SaveAsync(saved);
        var restoredFavorite = await favorites.FindAsync(saved.Id);

        Assert.Multiple(() =>
        {
            Assert.That(oldest.Id, Is.EqualTo("h000"));
            Assert.That(oldest.Plan, Is.EqualTo(plan));
            Assert.That(restoredFavorite, Is.EqualTo(saved));
        });
    }

    [Test]
    public async Task History_RecordingTheSameSessionTwice_IsIdempotent()
    {
        var adapter = new WorkoutHistoryAdapter(_location);
        await adapter.AppendAsync(UserDataFixtures.History("h"));
        await adapter.AppendAsync(UserDataFixtures.History("h"));

        Assert.That(await adapter.ListAsync(), Has.Count.EqualTo(1));
    }

    [Test]
    public async Task History_ConcurrentAppends_LoseNothing()
    {
        var adapter = new WorkoutHistoryAdapter(_location);

        await Task.WhenAll(Enumerable.Range(0, 25).Select(i => adapter.AppendAsync(UserDataFixtures.History($"h{i:00}", UserDataFixtures.Noon.AddMinutes(i)))));

        Assert.That((await adapter.ListAsync()).Select(e => e.Id).OrderBy(id => id, StringComparer.Ordinal), Is.EqualTo(Enumerable.Range(0, 25).Select(i => $"h{i:00}")));
    }

    [Test]
    public async Task History_ConcurrentAppendsThroughSeparateInstances_LoseNothing()
    {
        var first = new WorkoutHistoryAdapter(_location);
        var second = new WorkoutHistoryAdapter(_location);

        await Task.WhenAll(Enumerable.Range(0, 30).Select(i =>
            (i % 2 == 0 ? first : second).AppendAsync(UserDataFixtures.History($"h{i:00}", UserDataFixtures.Noon.AddMinutes(i)))));

        Assert.That(await new WorkoutHistoryAdapter(_location).ListAsync(), Has.Count.EqualTo(30));
    }

    [Test]
    public async Task History_ReadsStoredGoldenV1File()
    {
        Directory.CreateDirectory(_dir);
        await File.WriteAllTextAsync(Path.Combine(_dir, WorkoutHistoryAdapter.FileName),
            """{ "schemaVersion": 1, "entries": [ { "id": "h1", "completedAtMs": 1794398400000, "sport": "boxing", "objective": "power", "durationMs": 1260000, "status": "completed", "workoutPlanId": "w1", "paceAdjustments": [ { "offsetMs": 95000, "pacePercent": 80 }, { "offsetMs": 600000, "pacePercent": 110 } ] } ] }""");

        Assert.That(await new WorkoutHistoryAdapter(_location).ListAsync(), Is.EqualTo(new[] { UserDataFixtures.History("h1") }));
    }

    [Test]
    public async Task History_AppendPreservesAnUnsupportedPlanSnapshot()
    {
        Directory.CreateDirectory(_dir);
        var path = Path.Combine(_dir, WorkoutHistoryAdapter.FileName);
        await File.WriteAllTextAsync(path, """{"schemaVersion":1,"entries":[{"id":"h1","completedAtMs":1794398400000,"sport":"boxing","objective":"technique","durationMs":60000,"status":"completed","workoutPlanId":"w1","paceAdjustments":[],"plan":{"schemaVersion":99,"futureField":"keep-me"}}]}""");

        await new WorkoutHistoryAdapter(_location).AppendAsync(UserDataFixtures.History("h2"));

        using var document = System.Text.Json.JsonDocument.Parse(await File.ReadAllTextAsync(path));
        var plan = document.RootElement.GetProperty("entries").EnumerateArray().Single(entry => entry.GetProperty("id").GetString() == "h1").GetProperty("plan");
        Assert.That(plan.GetProperty("schemaVersion").GetInt32(), Is.EqualTo(99));
        Assert.That(plan.GetProperty("futureField").GetString(), Is.EqualTo("keep-me"));
    }

    [Test]
    public async Task History_FileOfNewerSchema_IsNeverOverwrittenByAppend()
    {
        const string newer = """{ "schemaVersion": 7, "entries": [] }""";
        var path = Path.Combine(_dir, WorkoutHistoryAdapter.FileName);
        Directory.CreateDirectory(_dir);
        await File.WriteAllTextAsync(path, newer);

        var ex = await AssertThrowsAsync(() => new WorkoutHistoryAdapter(_location).AppendAsync(UserDataFixtures.History()));

        Assert.That(ex.Error, Is.EqualTo(UserDataStoreError.UnsupportedSchemaVersion));
        Assert.That(await File.ReadAllTextAsync(path), Is.EqualTo(newer));
    }

    [Test]
    public async Task History_InvalidEntryOnDisk_FailsListWithInvalidContent()
    {
        Directory.CreateDirectory(_dir);
        await File.WriteAllTextAsync(Path.Combine(_dir, WorkoutHistoryAdapter.FileName), """{ "schemaVersion": 1, "entries": [ { "id": "x" } ] }""");

        Assert.That((await AssertThrowsAsync(() => new WorkoutHistoryAdapter(_location).ListAsync())).Error, Is.EqualTo(UserDataStoreError.InvalidContent));
    }

    // ---- favorites ----

    [Test]
    public async Task Favorites_SaveFindListRemove()
    {
        var adapter = new FavoriteWorkoutsAdapter(_location);
        var first = UserDataFixtures.Favorite("f1", UserDataFixtures.Noon.AddDays(-1));
        var second = UserDataFixtures.Favorite("f2", UserDataFixtures.Noon, "Second");
        await adapter.SaveAsync(first);
        await adapter.SaveAsync(second);

        Assert.That((await adapter.ListAsync()).Select(f => f.Id), Is.EqualTo(new[] { "f2", "f1" }));
        Assert.That((await adapter.FindAsync("f1"))!.Plan, Is.EqualTo(first.Plan));
        Assert.That(await adapter.FindAsync("nope"), Is.Null);
        Assert.That(await adapter.RemoveAsync("f1"), Is.True);
        Assert.That(await adapter.RemoveAsync("f1"), Is.False);
        Assert.That((await new FavoriteWorkoutsAdapter(_location).ListAsync()).Select(f => f.Id), Is.EqualTo(new[] { "f2" }));
    }

    [Test]
    public async Task Favorites_RestoreTheExactPlan_AfterReload()
    {
        var favorite = UserDataFixtures.Favorite();
        await new FavoriteWorkoutsAdapter(_location).SaveAsync(favorite);

        var restored = (await new FavoriteWorkoutsAdapter(_location).FindAsync(favorite.Id))!;

        Assert.That(restored.Plan, Is.EqualTo(favorite.Plan));
        Assert.That(restored.Plan.RandomSeed, Is.EqualTo(favorite.Plan.RandomSeed));
        Assert.That(restored.Name, Is.EqualTo(favorite.Name));
        Assert.That(restored.SavedAt, Is.EqualTo(favorite.SavedAt));
    }

    [Test]
    public async Task Favorites_SavingSameIdReplaces()
    {
        var adapter = new FavoriteWorkoutsAdapter(_location);
        await adapter.SaveAsync(UserDataFixtures.Favorite("f", name: "A"));
        await adapter.SaveAsync(UserDataFixtures.Favorite("f", name: "B"));

        var all = await adapter.ListAsync();
        Assert.That(all, Has.Count.EqualTo(1));
        Assert.That(all[0].Name, Is.EqualTo("B"));
    }

    [Test]
    public async Task Favorites_AddIfPlanAbsent_KeepsExistingAndIsAtomicUnderOverlap()
    {
        var plan = WorkoutPlanFixtures.Workout();
        var first = new FavoriteWorkoutsAdapter(_location);
        var second = new FavoriteWorkoutsAdapter(_location);

        var results = await Task.WhenAll(Enumerable.Range(0, 20).Select(i =>
            (i % 2 == 0 ? first : second).AddIfPlanAbsentAsync(new FavoriteWorkout($"f{i:00}", UserDataFixtures.Noon.AddMinutes(i), plan))));

        var all = await first.ListAsync();
        Assert.That(all, Has.Count.EqualTo(1));
        Assert.That(results.Select(r => r.Id).Distinct(), Is.EqualTo(new[] { all[0].Id }));
    }

    [Test]
    public async Task Favorites_FileOfNewerSchema_IsNeverOverwrittenBySaveOrRemove()
    {
        const string newer = """{ "schemaVersion": 3, "favorites": [] }""";
        var path = Path.Combine(_dir, FavoriteWorkoutsAdapter.FileName);
        Directory.CreateDirectory(_dir);
        await File.WriteAllTextAsync(path, newer);
        var adapter = new FavoriteWorkoutsAdapter(_location);

        Assert.That((await AssertThrowsAsync(() => adapter.SaveAsync(UserDataFixtures.Favorite()))).Error, Is.EqualTo(UserDataStoreError.UnsupportedSchemaVersion));
        Assert.That((await AssertThrowsAsync(() => adapter.RemoveAsync("f1"))).Error, Is.EqualTo(UserDataStoreError.UnsupportedSchemaVersion));
        Assert.That((await AssertThrowsAsync(() => adapter.AddIfPlanAbsentAsync(UserDataFixtures.Favorite()))).Error, Is.EqualTo(UserDataStoreError.UnsupportedSchemaVersion));
        Assert.That(await File.ReadAllTextAsync(path), Is.EqualTo(newer));
    }

    // ---- shared behaviour ----

    [Test]
    public void Location_MustBeAbsolute()
    {
        Assert.That(Assert.Throws<UserDataStoreException>(() => new UserPreferencesAdapter(new UserDataStorageLocation("relative/dir")))!.Error, Is.EqualTo(UserDataStoreError.Unavailable));
        Assert.That(Assert.Throws<UserDataStoreException>(() => new WorkoutHistoryAdapter(new UserDataStorageLocation(" ")))!.Error, Is.EqualTo(UserDataStoreError.Unavailable));
    }

    [Test]
    public async Task UnwritableLocation_IsReportedAsUnavailable()
    {
        // A regular file where the storage folder should be makes the folder impossible to create.
        Directory.CreateDirectory(Directory.GetParent(_dir)!.FullName);
        await File.WriteAllTextAsync(_dir, "in the way");

        var ex = await AssertThrowsAsync(() => new UserPreferencesAdapter(_location).SaveAsync(UserDataFixtures.Preferences()));

        Assert.That(ex.Error, Is.EqualTo(UserDataStoreError.Unavailable));
    }

    [Test]
    public async Task FailedWrite_KeepsThePreviousDocumentReadable()
    {
        var adapter = new UserPreferencesAdapter(_location);
        await adapter.SaveAsync(UserDataFixtures.Preferences());
        var path = Path.Combine(_dir, UserPreferencesAdapter.FileName);
        var before = await File.ReadAllTextAsync(path);

        // A folder squatting on the temp file name makes the write fail before the rename, exactly where a crash would leave the old file in place.
        Directory.CreateDirectory(path + ".tmp");
        var ex = await AssertThrowsAsync(() => adapter.SaveAsync(UserPreferences.Default));
        Directory.Delete(path + ".tmp");

        Assert.That(ex.Error, Is.EqualTo(UserDataStoreError.Unavailable));
        Assert.That(await File.ReadAllTextAsync(path), Is.EqualTo(before));
        Assert.That(await adapter.LoadAsync(), Is.EqualTo(UserDataFixtures.Preferences()));
    }

    [Test]
    public void CancelledToken_StopsTheOperation()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        Assert.CatchAsync<OperationCanceledException>(() => new WorkoutHistoryAdapter(_location).AppendAsync(UserDataFixtures.History(), cts.Token));
    }

    [Test]
    public async Task WrittenDocuments_AreReadableByThePureSerializers()
    {
        await new UserPreferencesAdapter(_location).SaveAsync(UserDataFixtures.Preferences());
        await new WorkoutHistoryAdapter(_location).AppendAsync(UserDataFixtures.History());
        await new FavoriteWorkoutsAdapter(_location).SaveAsync(UserDataFixtures.Favorite());

        Assert.That(PureUserPreferencesJson.Deserialize(await File.ReadAllTextAsync(Path.Combine(_dir, UserPreferencesAdapter.FileName))), Is.EqualTo(UserDataFixtures.Preferences()));
        Assert.That(PureWorkoutHistoryJson.Deserialize(await File.ReadAllTextAsync(Path.Combine(_dir, WorkoutHistoryAdapter.FileName))), Has.Count.EqualTo(1));
        Assert.That(PureFavoriteWorkoutsJson.Deserialize(await File.ReadAllTextAsync(Path.Combine(_dir, FavoriteWorkoutsAdapter.FileName))), Has.Count.EqualTo(1));
        Assert.That(Directory.GetFiles(_dir, "*.tmp"), Is.Empty);
    }

    private static async Task<UserDataStoreException> AssertThrowsAsync(Func<Task> action)
    {
        try
        {
            await action();
        }
        catch (UserDataStoreException ex)
        {
            return ex;
        }

        Assert.Fail("Expected a UserDataStoreException.");
        return null!;
    }
}
