namespace Ccw.Sports.BoxingTrainer.Application.Features.Notifications.Commands;

/// <summary>Requests enabling or disabling the fixed StarterKit sample notification rule.</summary>
public sealed record SetSampleNotificationRuleEnabledCommand(bool Enabled);
