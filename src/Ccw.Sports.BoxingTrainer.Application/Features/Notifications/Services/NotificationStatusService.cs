using Ccw.Sports.BoxingTrainer.Application.Features.Notifications.Queries;
using Ccw.Foundation.Notifications;

namespace Ccw.Sports.BoxingTrainer.Application.Features.Notifications.Services;

/// <summary>
/// Reads rules and permission for the notifications screen without causing a system prompt.
/// It presents compact app-owned rule data instead of exposing Foundation records to the UI.
/// </summary>
public sealed class NotificationStatusService(NotificationRuleManager manager, INotificationPermission permission)
{
    /// <summary>Returns whether the sample rule is enabled, treating an unsaved sample as disabled.</summary>
    public Task<bool> Handle(GetSampleNotificationRuleEnabledQuery query, CancellationToken cancellationToken) =>
        Task.FromResult(manager.GetRules().FirstOrDefault(rule => rule.Id == SampleNotificationRuleType.SampleRuleId)?.Enabled ?? false);

    /// <summary>Reads the current operating-system permission without requesting it.</summary>
    public Task<NotificationPermissionStatus> Handle(GetNotificationPermissionQuery query, CancellationToken cancellationToken) =>
        permission.GetStatusAsync(cancellationToken);
}
