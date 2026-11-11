using Ccw.Boxing.BoxingTrainer.Ports.Contracts.Driving;
using Ccw.Boxing.BoxingTrainer.Primitives.Features.Widgets;
using Ccw.Foundation.Logging;
using Ccw.Foundation.Logging.Abstractions;
using Ccw.Foundation.Widgets;

namespace Ccw.Boxing.BoxingTrainer.Maui.iOS.Features.Widgets.Infrastructure;

/// <summary>
/// iOS implementation of <see cref="IWidgetUpdaterPort"/> and the reference for consuming Foundation's widget package: it publishes the saved appearance
/// and the sample widget's state into the coordinated App Group documents the WidgetKit extension reads, then asks WidgetKit to reload the timelines of
/// every kind in <see cref="WidgetKinds.All"/>. The state goes through Foundation's <see cref="IWidgetSnapshotStore{T}"/> with a bounded
/// compare-and-swap, so a competing publication by the extension is never overwritten. A failure keeps the previously shared data and never breaks
/// the caller.
/// </summary>
public sealed class IosWidgetUpdaterAdapter(
    IWidgetSnapshotStore<SampleWidgetSnapshot> store,
    IosWidgetSettingsWriter settingsWriter,
    IWidgetTimelineReloader reloader,
    IAppLogger logger) : IWidgetUpdaterPort
{
    private const int MaxAttempts = 3;

    /// <inheritdoc />
    public async Task RefreshWidgetsAsync()
    {
        try
        {
            settingsWriter.Publish();
            await PublishNextSnapshotAsync();
        }
        catch (Exception exception)
        {
            // A failed refresh preserves the shared last state and must not break the caller.
            logger.Error(LogCategories.Lifecycle, "Apple widget publication failed; retaining shared data.", exception);
        }
        finally
        {
            await ReloadAsync();
        }
    }

    /// <inheritdoc />
    public async Task ScheduleAutoRefreshAsync()
    {
        try
        {
            settingsWriter.Publish();
        }
        catch (Exception exception)
        {
            logger.Error(LogCategories.Lifecycle, "Apple widget scheduling preferences could not be published.", exception);
        }

        await ReloadAsync();
    }

    private async Task PublishNextSnapshotAsync()
    {
        for (var attempt = 0; attempt < MaxAttempts; attempt++)
        {
            var read = await store.ReadAsync();
            if (read.Status is WidgetSnapshotReadStatus.UnsupportedVersion or WidgetSnapshotReadStatus.Cancelled or WidgetSnapshotReadStatus.IoFailure)
            {
                logger.Warn(LogCategories.Lifecycle, $"Apple widget snapshot retained: {read.Status}.");
                return;
            }

            var existing = read.Snapshot;
            var now = DateTimeOffset.UtcNow;
            var next = PureSampleWidgetSnapshot.Next(existing?.Payload, now);
            var fetched = existing is not null && existing.FetchedAtUtc > now ? existing.FetchedAtUtc : now;
            var candidate = new WidgetSnapshotEnvelope<SampleWidgetSnapshot>(1, PureSampleWidgetSnapshot.CalculateSourceRevision(next), fetched, fetched, next);
            var result = await store.PublishIfUnchangedAsync(candidate, existing?.SourceRevision);
            if (result.Status == WidgetSnapshotPublishStatus.BaseChanged)
                continue;

            if (result.Status is not (WidgetSnapshotPublishStatus.Published or WidgetSnapshotPublishStatus.RejectedEqualRevision or WidgetSnapshotPublishStatus.RejectedOlderRevision))
                logger.Warn(LogCategories.Lifecycle, $"Apple widget publication retained shared state: {result.Status}.");
            return;
        }

        logger.Warn(LogCategories.Lifecycle, "Apple widget publication deferred after concurrent snapshot changes.");
    }

    private async Task ReloadAsync()
    {
        try
        {
            await reloader.ReloadAsync(WidgetKinds.All);
        }
        catch (Exception exception)
        {
            logger.Error(LogCategories.Lifecycle, "Apple widget timeline reload failed.", exception);
        }
    }
}
