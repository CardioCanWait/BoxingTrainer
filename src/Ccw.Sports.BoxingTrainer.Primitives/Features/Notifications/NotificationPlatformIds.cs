namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Notifications;

/// <summary>
/// Holds stable platform identifiers shared by native configuration and notification composition wiring.
/// Keeping the iOS refresh identifier here lets the plist declaration and runtime scheduler use the same value.
/// </summary>
public static class NotificationPlatformIds
{
    /// <summary>iOS background refresh task identifier declared in the app's Info.plist.</summary>
    public const string IosRefreshTaskIdentifier = "com.cardiocanwait.sports.boxingtrainer.notifications.refresh";
}
