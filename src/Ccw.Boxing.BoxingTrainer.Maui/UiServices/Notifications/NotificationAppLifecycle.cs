using Ccw.Boxing.BoxingTrainer.Application.Features.Notifications.Commands;
using Ccw.Boxing.BoxingTrainer.Application.Features.Notifications.Services;
using Ccw.Boxing.BoxingTrainer.Primitives.Features.Notifications;
using Ccw.Foundation.Logging.Abstractions;

namespace Ccw.Boxing.BoxingTrainer.Maui.UiServices.Notifications;

/// <summary>
/// Restores notification scheduling once and evaluates rules when a MAUI window returns to the foreground.
/// It throttles rapid activations and logs failures so native lifecycle events never surface notification errors to users.
/// </summary>
public sealed class NotificationAppLifecycle(NotificationRunService runs, IAppLogger logger, TimeProvider? timeProvider = null)
{
    private readonly TimeProvider _time = timeProvider ?? TimeProvider.System;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private DateTimeOffset? _lastRunUtc;
    private bool _triggerSynced;

    /// <summary>Attaches foreground handling to a window after the application root has been created.</summary>
    public void Attach(Window window) => window.Activated += async (_, _) => await HandleForegroundAsync().ConfigureAwait(false);

    /// <summary>Handles a foreground activation; public for deterministic lifecycle tests.</summary>
    public async Task HandleForegroundAsync()
    {
        if (!await _gate.WaitAsync(0).ConfigureAwait(false))
            return;

        try
        {
            var now = _time.GetUtcNow();
            if (!PureNotificationForegroundThrottle.ShouldRun(_lastRunUtc, now))
                return;

            if (!_triggerSynced)
            {
                await runs.Handle(new SyncNotificationTriggerCommand(), CancellationToken.None).ConfigureAwait(false);
                _triggerSynced = true;
            }

            await runs.Handle(new RunNotificationsCommand(), CancellationToken.None).ConfigureAwait(false);
            _lastRunUtc = now;
        }
        catch (Exception exception)
        {
            logger.Error(Ccw.Foundation.Logging.LogCategories.Notifications, "Checking notification rules on foreground failed.", exception);
        }
        finally
        {
            _gate.Release();
        }
    }
}
