using Ccw.Boxing.BoxingTrainer.Primitives.Features.Notifications;
using Ccw.Foundation.Notifications;

namespace Ccw.Boxing.BoxingTrainer.Maui.UiServices.Notifications;

/// <summary>
/// Connects notification taps to registered Shell destinations.
/// Foundation's <see cref="NotificationActivationDispatcher"/> queues cold-start activations until this handler is attached,
/// while this class keeps route policy in primitives and dispatches navigation directly to Shell on the UI thread.
/// </summary>
public sealed class NotificationRouteNavigator
{
    private readonly Action<Func<string, Task>> _setHandler;
    private readonly Func<string, Task>? _testNavigate;

    public NotificationRouteNavigator(NotificationActivationDispatcher dispatcher)
    {
        _setHandler = dispatcher.SetHandler;
    }

    internal NotificationRouteNavigator(Action<Func<string, Task>> setHandler, Func<string, Task>? navigate = null)
    {
        _setHandler = setHandler;
        _testNavigate = navigate;
    }

    /// <summary>Registers the app route handler once the Shell exists.</summary>
    public void Attach() => _setHandler(OpenAsync);

    private Task OpenAsync(string route)
    {
        var destination = PureNotificationRoutes.Normalize(route) == PureNotificationRoutes.Notifications
            ? AppShell.NotificationsRoute
            : $"//{AppShell.HomeRoute}";

        return _testNavigate is not null
            ? _testNavigate(destination)
            : MainThread.InvokeOnMainThreadAsync(() => Shell.Current is { } shell ? shell.GoToAsync(destination) : Task.CompletedTask);
    }
}
