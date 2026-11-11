using Ccw.Boxing.BoxingTrainer.Adapters.Driven.Features.CuratedCatalog.Infrastructure;
using Microsoft.Extensions.Logging.Abstractions;
using NUnit.Framework;

namespace Ccw.Boxing.BoxingTrainer.Tests.Unit.Features.CuratedCatalog;

[TestFixture]
public sealed class FileCuratedWorkoutCacheAdapterTests
{
    private string _root = null!;
    private FileCuratedWorkoutCacheAdapter _cache = null!;

    [SetUp]
    public void SetUp()
    {
        _root = Path.Combine(Path.GetTempPath(), "bxt-cache-" + Guid.NewGuid().ToString("N"));
        _cache = new FileCuratedWorkoutCacheAdapter(_root, NullLogger<FileCuratedWorkoutCacheAdapter>.Instance);
    }

    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    [Test]
    public async Task ReadsReturnNullBeforeAnythingIsStored()
    {
        Assert.That(await _cache.ReadIndexAsync(), Is.Null);
        Assert.That(await _cache.ReadWorkoutAsync("a-v1-0123456789abcdef"), Is.Null);
        Assert.That(await _cache.ListWorkoutKeysAsync(), Is.Empty);
    }

    [Test]
    public async Task IndexAndWorkoutsRoundTripAndOverwrite()
    {
        Assert.That(await _cache.WriteIndexAsync([1]), Is.True);
        Assert.That(await _cache.WriteIndexAsync([2, 2]), Is.True);
        Assert.That(await _cache.WriteWorkoutAsync("a-v1-0123456789abcdef", [7, 7]), Is.True);

        Assert.That(await _cache.ReadIndexAsync(), Is.EqualTo(new byte[] { 2, 2 }));
        Assert.That(await _cache.ReadWorkoutAsync("a-v1-0123456789abcdef"), Is.EqualTo(new byte[] { 7, 7 }));
    }

    [Test]
    public async Task WriteLeavesNoTemporaryFileBehind()
    {
        await _cache.WriteWorkoutAsync("a-v1-0123456789abcdef", [1]);

        Assert.That(Directory.GetFiles(Path.Combine(_root, "workouts")).Select(Path.GetFileName), Is.EqualTo(new[] { "a-v1-0123456789abcdef.json" }));
    }

    [Test]
    public async Task ListAndDeleteWorkoutKeys()
    {
        await _cache.WriteWorkoutAsync("a-v1-0123456789abcdef", [1]);
        await _cache.WriteWorkoutAsync("b-v2-fedcba9876543210", [1]);

        Assert.That(await _cache.ListWorkoutKeysAsync(), Is.EquivalentTo(new[] { "a-v1-0123456789abcdef", "b-v2-fedcba9876543210" }));
        Assert.That(await _cache.DeleteWorkoutAsync("a-v1-0123456789abcdef"), Is.True);
        Assert.That(await _cache.DeleteWorkoutAsync("a-v1-0123456789abcdef"), Is.True, "deleting an absent file counts as removed");
        Assert.That(await _cache.ReadWorkoutAsync("a-v1-0123456789abcdef"), Is.Null);
    }

    [TestCase("../escape")]
    [TestCase("a/b")]
    [TestCase("a\\b")]
    [TestCase("")]
    [TestCase(".hidden")]
    public async Task UnsafeKeysAreRefusedAndNeverTouchTheFileSystem(string key)
    {
        Assert.That(await _cache.WriteWorkoutAsync(key, [1]), Is.False);
        Assert.That(await _cache.ReadWorkoutAsync(key), Is.Null);
        Assert.That(await _cache.DeleteWorkoutAsync(key), Is.False);
        Assert.That(Directory.Exists(_root), Is.False);
    }

    [Test]
    public async Task WriteFailsGracefullyWhenRootIsAFile()
    {
        File.WriteAllBytes(_root, [1]);
        try
        {
            Assert.That(await _cache.WriteIndexAsync([1]), Is.False);
            Assert.That(await _cache.WriteWorkoutAsync("a-v1-0123456789abcdef", [1]), Is.False);
            Assert.That(await _cache.ListWorkoutKeysAsync(), Is.Empty);
        }
        finally
        {
            File.Delete(_root);
        }
    }

    [Test]
    public async Task ListRemovesLeftoverTemporaryFilesWithoutReportingThemAsWorkouts()
    {
        await _cache.WriteWorkoutAsync("live-v1-0123456789abcdef", [1]);
        var liveTemp = Path.Combine(_root, "workouts", "live-v1-0123456789abcdef.json.tmp");
        var staleTemp = Path.Combine(_root, "workouts", "stale-v1-0123456789abcdef.json.tmp");
        File.WriteAllBytes(liveTemp, [9]);
        File.WriteAllBytes(staleTemp, [9]);

        var keys = await _cache.ListWorkoutKeysAsync();

        Assert.That(keys, Is.EqualTo(new[] { "live-v1-0123456789abcdef" }));
        Assert.That(File.Exists(liveTemp) || File.Exists(staleTemp), Is.False);
        Assert.That(await _cache.ReadWorkoutAsync("live-v1-0123456789abcdef"), Is.EqualTo(new byte[] { 1 }));
    }

    [Test]
    public async Task DeleteAlsoRemovesItsTemporaryFile()
    {
        await _cache.WriteWorkoutAsync("a-v1-0123456789abcdef", [1]);
        var temp = Path.Combine(_root, "workouts", "a-v1-0123456789abcdef.json.tmp");
        File.WriteAllBytes(temp, [9]);

        await _cache.DeleteWorkoutAsync("a-v1-0123456789abcdef");

        Assert.That(File.Exists(temp), Is.False);
    }

    [Test]
    public async Task OversizedCachedFilesAreIgnored()
    {
        Directory.CreateDirectory(Path.Combine(_root, "workouts"));
        File.WriteAllBytes(Path.Combine(_root, "index.json"), new byte[1024 * 1024 + 1]);
        File.WriteAllBytes(Path.Combine(_root, "workouts", "big-v1-0123456789abcdef.json"), new byte[1024 * 1024 + 1]);

        Assert.That(await _cache.ReadIndexAsync(), Is.Null);
        Assert.That(await _cache.ReadWorkoutAsync("big-v1-0123456789abcdef"), Is.Null);
    }
}
