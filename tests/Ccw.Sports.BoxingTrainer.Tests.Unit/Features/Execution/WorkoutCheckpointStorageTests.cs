using Ccw.Sports.BoxingTrainer.Adapters.Driven.Features.UserData.Infrastructure;
using Ccw.Sports.BoxingTrainer.Domain.Execution;
using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Primitives.Features.UserData;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Execution;

/// <summary>The checkpoint slot: JSON contract and the file-backed adapter, against a real temporary folder.</summary>
[TestFixture]
public sealed class WorkoutCheckpointStorageTests
{
    private string _dir = null!;
    private UserDataStorageLocation _location = null!;

    private static WorkoutCheckpoint Sample(WorkoutExecutionState state = WorkoutExecutionState.Active, bool paused = true) =>
        new("w1", new DateTimeOffset(2026, 3, 1, 10, 0, 0, 250, TimeSpan.Zero), 2, state, paused, TimeSpan.FromSeconds(12), 1, TimeSpan.FromSeconds(7.5),
            TimeSpan.FromMinutes(9), 80, [new PaceAdjustment(TimeSpan.FromSeconds(30), 125), new PaceAdjustment(TimeSpan.FromMinutes(2), 80)], "history-1");

    [SetUp]
    public void SetUp()
    {
        _dir = Path.Combine(Path.GetTempPath(), "bxt7-" + Guid.NewGuid().ToString("N"), "user-data");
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

    [TestCase(WorkoutExecutionState.Active, true)]
    [TestCase(WorkoutExecutionState.Resting, false)]
    [TestCase(WorkoutExecutionState.Preparing, false)]
    public void Json_RoundTripsEveryField(WorkoutExecutionState state, bool paused)
    {
        var checkpoint = Sample(state, paused);
        Assert.That(PureWorkoutCheckpointJson.Deserialize(PureWorkoutCheckpointJson.Serialize(checkpoint)), Is.EqualTo(checkpoint));
    }

    [Test]
    public void Json_EmptySlotReadsAsNull()
    {
        Assert.That(PureWorkoutCheckpointJson.Deserialize(PureWorkoutCheckpointJson.SerializeEmpty()), Is.Null);
    }

    [Test]
    public void Json_OlderCheckpointWithoutHistoryIdStillLoads()
    {
        var older = PureWorkoutCheckpointJson.Serialize(Sample()).Replace("\"historyEntryId\": \"history-1\",", string.Empty, StringComparison.Ordinal);

        Assert.That(PureWorkoutCheckpointJson.Deserialize(older)!.HistoryEntryId, Is.Null);
    }

    [TestCase("{\"schemaVersion\":9}", UserDataStoreError.UnsupportedSchemaVersion)]
    [TestCase("{}", UserDataStoreError.MissingSchemaVersion)]
    [TestCase("not json", UserDataStoreError.Malformed)]
    [TestCase("{\"schemaVersion\":1,\"checkpoint\":{\"workoutPlanId\":\"w\"}}", UserDataStoreError.InvalidContent)]
    public void Json_RejectsBadDocuments(string json, UserDataStoreError expected) =>
        Assert.That(Assert.Throws<UserDataStoreException>(() => PureWorkoutCheckpointJson.Deserialize(json))!.Error, Is.EqualTo(expected));

    [Test]
    public void Json_RejectsUnknownStateAndInvariantViolations()
    {
        var good = PureWorkoutCheckpointJson.Serialize(Sample());
        Assert.That(Assert.Throws<UserDataStoreException>(() => PureWorkoutCheckpointJson.Deserialize(good.Replace("\"active\"", "\"paused\"")))!.Error, Is.EqualTo(UserDataStoreError.InvalidContent));
        Assert.That(Assert.Throws<UserDataStoreException>(() => PureWorkoutCheckpointJson.Deserialize(good.Replace("\"pacePercent\": 80,", "\"pacePercent\": 5,")))!.Error, Is.EqualTo(UserDataStoreError.InvalidContent));
    }

    [Test]
    public async Task Adapter_MissingFileLoadsNull_SaveLoadClearRoundTrip()
    {
        var adapter = new WorkoutCheckpointAdapter(_location);
        Assert.That(await adapter.LoadAsync(), Is.Null);
        await adapter.SaveAsync(Sample());
        Assert.That(await new WorkoutCheckpointAdapter(_location).LoadAsync(), Is.EqualTo(Sample()));

        await adapter.SaveAsync(Sample(WorkoutExecutionState.Resting, false));
        Assert.That((await adapter.LoadAsync())!.State, Is.EqualTo(WorkoutExecutionState.Resting));
        Assert.That(Directory.GetFiles(_dir), Is.EqualTo(new[] { Path.Combine(_dir, WorkoutCheckpointAdapter.FileName) }));

        await adapter.ClearAsync();
        Assert.That(await adapter.LoadAsync(), Is.Null);
        await adapter.ClearAsync();
        Assert.That(await adapter.LoadAsync(), Is.Null);
    }

    [Test]
    public async Task Adapter_CorruptSlotLoadsNullAndIsReplacedBySave()
    {
        Directory.CreateDirectory(_dir);
        var path = Path.Combine(_dir, WorkoutCheckpointAdapter.FileName);
        await File.WriteAllTextAsync(path, "{ truncated");
        var adapter = new WorkoutCheckpointAdapter(_location);

        Assert.That(await adapter.LoadAsync(), Is.Null);
        await adapter.SaveAsync(Sample());
        Assert.That(await adapter.LoadAsync(), Is.EqualTo(Sample()));
        Assert.That(File.Exists(path + ".corrupt"), Is.True);
    }

    [Test]
    public async Task Adapter_SlotFromANewerAppVersionLoadsNullButIsNeverOverwritten()
    {
        Directory.CreateDirectory(_dir);
        var path = Path.Combine(_dir, WorkoutCheckpointAdapter.FileName);
        await File.WriteAllTextAsync(path, "{\"schemaVersion\":99}");
        var adapter = new WorkoutCheckpointAdapter(_location);

        Assert.That(await adapter.LoadAsync(), Is.Null);
        var ex = Assert.ThrowsAsync<UserDataStoreException>(() => adapter.SaveAsync(Sample()));
        Assert.That(ex!.Error, Is.EqualTo(UserDataStoreError.UnsupportedSchemaVersion));
        Assert.That(await File.ReadAllTextAsync(path), Is.EqualTo("{\"schemaVersion\":99}"));
    }

    [Test]
    public void Adapter_UnreadableStorageIsReportedNotMistakenForAnEmptySlot()
    {
        // A directory where the file should be makes the read fail with an I/O error rather than a content error.
        Directory.CreateDirectory(Path.Combine(_dir, WorkoutCheckpointAdapter.FileName));
        var ex = Assert.ThrowsAsync<UserDataStoreException>(() => new WorkoutCheckpointAdapter(_location).LoadAsync());
        Assert.That(ex!.Error, Is.EqualTo(UserDataStoreError.Unavailable));
    }
}
