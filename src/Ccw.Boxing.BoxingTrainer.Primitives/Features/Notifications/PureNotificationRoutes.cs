namespace Ccw.Boxing.BoxingTrainer.Primitives.Features.Notifications;

/// <summary>
/// Defines the app-owned routes carried by notification taps so platform notification code stays independent of Shell details.
/// The MAUI navigator translates these stable values into registered UI routes.
/// </summary>
public static class PureNotificationRoutes
{
    /// <summary>Route to the app's primary page.</summary>
    public const string Home = "home";

    /// <summary>Route to the notification settings page.</summary>
    public const string Notifications = "notifications";

    /// <summary>Returns the canonical supported route or the primary route for unknown input.</summary>
    public static string Normalize(string? route) => route switch
    {
        Home => Home,
        Notifications => Notifications,
        _ => Home,
    };
}
