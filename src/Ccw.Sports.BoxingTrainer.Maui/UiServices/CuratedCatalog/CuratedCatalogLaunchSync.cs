using Ccw.Sports.BoxingTrainer.Application.Features.CuratedCatalog.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.CuratedCatalog.Services;
using Ccw.Foundation.Logging.Abstractions;

namespace Ccw.Sports.BoxingTrainer.Maui.UiServices.CuratedCatalog;

/// <summary>
/// Starts the curated catalog sync once per app start as a background task, so launch never waits for the network: <see cref="Start"/> returns
/// immediately and the sync runs on the thread pool. The previously cached workouts stay available while it runs and when it fails; the outcome
/// is only logged (details at the service's result), never shown to the user. Unexpected exceptions are logged and swallowed because a background
/// refresh must not crash the app.
/// </summary>
public sealed class CuratedCatalogLaunchSync(CuratedCatalogService catalog, IAppLogger logger)
{
    private const string LogTag = "CuratedCatalog";
    private int _started;

    /// <summary>Starts the sync in the background; calling it again in the same app run does nothing.</summary>
    public void Start()
    {
        if (Interlocked.Exchange(ref _started, 1) != 0)
        {
            return;
        }

        _ = Task.Run(RunAsync);
    }

    /// <summary>Runs one sync and logs its outcome; public so the behavior can be tested deterministically.</summary>
    public async Task RunAsync()
    {
        try
        {
            var result = await catalog.Handle(new SyncCuratedCatalogCommand(), CancellationToken.None).ConfigureAwait(false);
            logger.Info(LogTag, $"Sync {result.Outcome}: {result.Added} added, {result.Updated} updated, {result.Removed} removed, {result.Problems.Count} problem(s).");
        }
        catch (Exception exception)
        {
            logger.Error(LogTag, $"Sync failed unexpectedly: {exception.Message}");
        }
    }
}
