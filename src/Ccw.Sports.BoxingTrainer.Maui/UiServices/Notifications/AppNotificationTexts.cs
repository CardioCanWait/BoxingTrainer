using Ccw.Sports.BoxingTrainer.Primitives.Features.Notifications;
using Ccw.Foundation.Notifications;

namespace Ccw.Sports.BoxingTrainer.Maui.UiServices.Notifications;

/// <summary>
/// Reads notification copy from the current MAUI resource culture at call time.
/// Foundation stores these providers so notifications and channels follow language changes made after service construction.
/// </summary>
public static class AppNotificationTexts
{
    /// <summary>Creates the localized sample-rule text for the current resource culture.</summary>
    public static NotificationTexts Create() => new(
        AppResources.NotificationChannelName,
        AppResources.NotificationChannelDescription,
        AppResources.SampleNotificationTitle,
        AppResources.SampleNotificationBody);

    /// <summary>Creates localized operating-system channel labels for the current resource culture.</summary>
    public static NotificationChannelTexts CreateChannelTexts() =>
        new(AppResources.NotificationChannelName, AppResources.NotificationChannelDescription);
}
