using Ccw.Boxing.BoxingTrainer.Application.Features.Notifications.Commands;
using Ccw.Foundation.Notifications;

namespace Ccw.Boxing.BoxingTrainer.Application.Features.Notifications.Services;

/// <summary>
/// Handles user changes to notification rules through Foundation's manager.
/// It keeps UI callers independent of rule storage, permission prompting, and operating-system scheduling.
/// </summary>
public sealed class NotificationRulesService(NotificationRuleManager manager, INotificationPermission permission)
{
    /// <summary>Changes the StarterKit sample rule, creating its default record the first time it is enabled.</summary>
    public async Task<NotificationPermissionStatus> Handle(SetSampleNotificationRuleEnabledCommand command, CancellationToken cancellationToken)
    {
        var rule = manager.GetRules().FirstOrDefault(item => item.Id == SampleNotificationRuleType.SampleRuleId);
        if (rule is null && !command.Enabled)
            return await permission.GetStatusAsync(cancellationToken).ConfigureAwait(false);

        var updated = (rule ?? SampleNotificationRuleType.DefaultRule) with { Enabled = command.Enabled };
        return await manager.UpsertAsync(updated, cancellationToken).ConfigureAwait(false);
    }

}
