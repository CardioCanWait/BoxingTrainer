using Ccw.Sports.BoxingTrainer.Application.Features.Notifications.Commands;
using Ccw.Foundation.Notifications;

namespace Ccw.Sports.BoxingTrainer.Application.Features.Notifications.Services;

/// <summary>
/// Coordinates explicit notification runs and schedule restoration at app startup.
/// Foundation owns rule evaluation and trigger behavior; this service gives lifecycle code a narrow application entry point.
/// </summary>
public sealed class NotificationRunService(NotificationEngine engine, NotificationRuleManager manager)
{
    /// <summary>Evaluates enabled notification rules once.</summary>
    public Task Handle(RunNotificationsCommand command, CancellationToken cancellationToken) => engine.RunAsync(cancellationToken);

    /// <summary>Restores the operating-system schedule from saved enabled rules.</summary>
    public Task Handle(SyncNotificationTriggerCommand command, CancellationToken cancellationToken) => manager.SyncTriggerAsync(cancellationToken);
}
