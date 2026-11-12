using Ccw.Boxing.BoxingTrainer.Adapters.Driven.Features.Adaptation.Infrastructure;
using Ccw.Boxing.BoxingTrainer.Adapters.Driven.Features.UserData.Infrastructure;
using Ccw.Boxing.BoxingTrainer.Domain.UserData;
using NUnit.Framework;

namespace Ccw.Boxing.BoxingTrainer.Tests.Unit.Features.Adaptation;

/// <summary>Integration tests of the file-backed training-profile adapter against a real temporary folder.</summary>
[TestFixture]
public sealed class TrainingProfileAdapterTests
{
    private string _dir = null!;
    private UserDataStorageLocation _location = null!;

    [SetUp]
    public void SetUp()
    {
        _dir = Path.Combine(Path.GetTempPath(), "bxt9-" + Guid.NewGuid().ToString("N"), "user-data");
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

    [Test]
    public async Task Load_MissingFile_ReturnsNullAndCreatesNothing()
    {
        Assert.That(await new TrainingProfileAdapter(_location).LoadAsync(), Is.Null);
        Assert.That(Directory.Exists(_dir), Is.False);
    }

    [Test]
    public async Task SaveThenLoad_SurvivesANewInstance_AndLeavesNoTempFile()
    {
        await new TrainingProfileAdapter(_location).SaveAsync(AdaptationFixtures.Profile());

        Assert.That(await new TrainingProfileAdapter(_location).LoadAsync(), Is.EqualTo(AdaptationFixtures.Profile()));
        Assert.That(Directory.GetFiles(_dir), Is.EqualTo(new[] { Path.Combine(_dir, TrainingProfileAdapter.FileName) }));
    }

    [Test]
    public async Task Save_NewerSchemaFile_IsReportedAndNeverOverwritten()
    {
        const string newer = """{ "schemaVersion": 2, "profile": { "somethingNew": true } }""";
        var path = Path.Combine(_dir, TrainingProfileAdapter.FileName);
        Directory.CreateDirectory(_dir);
        await File.WriteAllTextAsync(path, newer);

        var ex = Assert.ThrowsAsync<UserDataStoreException>(() => new TrainingProfileAdapter(_location).SaveAsync(AdaptationFixtures.Profile()));

        Assert.That(ex!.Error, Is.EqualTo(UserDataStoreError.UnsupportedSchemaVersion));
        Assert.That(await File.ReadAllTextAsync(path), Is.EqualTo(newer));
    }

    [Test]
    public async Task CorruptFile_FailsToLoad_ButSaveQuarantinesItAndRecovers()
    {
        const string garbage = "{ definitely not json";
        var path = Path.Combine(_dir, TrainingProfileAdapter.FileName);
        Directory.CreateDirectory(_dir);
        await File.WriteAllTextAsync(path, garbage);
        var adapter = new TrainingProfileAdapter(_location);

        Assert.ThrowsAsync<UserDataStoreException>(() => adapter.LoadAsync());
        await adapter.SaveAsync(AdaptationFixtures.Profile());

        Assert.That(await adapter.LoadAsync(), Is.EqualTo(AdaptationFixtures.Profile()));
        Assert.That(await File.ReadAllTextAsync(path + ".corrupt"), Is.EqualTo(garbage));
    }
}
