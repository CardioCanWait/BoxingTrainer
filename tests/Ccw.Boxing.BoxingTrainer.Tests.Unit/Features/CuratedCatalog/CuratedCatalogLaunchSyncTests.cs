using Ccw.Boxing.BoxingTrainer.Application.Features.CuratedCatalog.Services;
using Ccw.Boxing.BoxingTrainer.Maui.UiServices.CuratedCatalog;
using Ccw.Boxing.BoxingTrainer.Ports.Contracts.Driven;
using Ccw.Foundation.Logging.Abstractions;
using NSubstitute;
using NUnit.Framework;

namespace Ccw.Boxing.BoxingTrainer.Tests.Unit.Features.CuratedCatalog;

[TestFixture]
public sealed class CuratedCatalogLaunchSyncTests
{
    /// <summary>A source whose catalog download stays pending until released, standing in for a slow network.</summary>
    private sealed class BlockedSource : ICuratedCatalogSourcePort
    {
        public TaskCompletionSource<byte[]?> Gate { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task<byte[]?> FetchCatalogAsync(CancellationToken cancellationToken = default) => Gate.Task;

        public Task<byte[]?> FetchWorkoutAsync(string relativePath, CancellationToken cancellationToken = default) => Task.FromResult<byte[]?>(null);
    }

    [Test]
    public void Start_ReturnsImmediatelyWhileTheNetworkIsStillPending()
    {
        var source = new BlockedSource();
        var sync = new CuratedCatalogLaunchSync(new CuratedCatalogService(source, new InMemoryCuratedCache()), Substitute.For<IAppLogger>());

        var started = Task.Run(sync.Start);

        Assert.That(started.Wait(TimeSpan.FromSeconds(2)), Is.True, "Start must not wait for the sync");
        source.Gate.SetResult(null);
    }

    [Test]
    public async Task Run_WhenOffline_LogsOutcomeAndDoesNotThrow()
    {
        var source = new FakeCatalogSource { Online = false };
        var logger = Substitute.For<IAppLogger>();
        var sync = new CuratedCatalogLaunchSync(new CuratedCatalogService(source, new InMemoryCuratedCache()), logger);

        await sync.RunAsync();

        logger.Received().Info("CuratedCatalog", Arg.Is<string>(m => m.Contains("Offline")), Arg.Any<string>(), Arg.Any<string>());
    }

    [Test]
    public async Task Run_WhenTheSyncThrowsUnexpectedly_LogsErrorAndDoesNotThrow()
    {
        var source = Substitute.For<ICuratedCatalogSourcePort>();
        source.FetchCatalogAsync(Arg.Any<CancellationToken>()).Returns<Task<byte[]?>>(_ => throw new InvalidOperationException("boom"));
        var logger = Substitute.For<IAppLogger>();
        var sync = new CuratedCatalogLaunchSync(new CuratedCatalogService(source, new InMemoryCuratedCache()), logger);

        await sync.RunAsync();

        logger.Received().Error("CuratedCatalog", Arg.Is<string>(m => m.Contains("boom")), Arg.Any<Exception?>(), Arg.Any<string>(), Arg.Any<string>());
    }
}
