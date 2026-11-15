using Ccw.Sports.BoxingTrainer.Application.Features.Notifications;
using Ccw.Sports.BoxingTrainer.Application.Features.Notifications.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Notifications.Services;
using Ccw.Sports.BoxingTrainer.Maui;
using Ccw.Sports.BoxingTrainer.Maui.Features.Notifications.ViewModels;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Notifications;
using Ccw.Foundation.Abstractions;
using Ccw.Foundation.Logging.Abstractions;
using Ccw.Foundation.Notifications;
using Ccw.Foundation.Telemetry;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Notifications;

/// <summary>Checks notification settings presentation and notification-tap routing at the MAUI boundary.</summary>
[TestFixture]
public sealed class NotificationUiTests
{
    [Test]
    public async Task NotificationRouteNavigatesToExpectedDestination()
    {
        Func<string, Task>? handler = null;
        var destinations = new List<string>();
        var navigator = new NotificationRouteNavigator(callback => handler = callback, destination =>
        {
            destinations.Add(destination);
            return Task.CompletedTask;
        });
        navigator.Attach();

        await handler!("notifications");

        Assert.That(destinations, Is.EqualTo([AppShell.NotificationsRoute]));
    }

    [Test]
    public async Task UnknownRouteNavigatesToHome()
    {
        Func<string, Task>? handler = null;
        var destinations = new List<string>();
        var navigator = new NotificationRouteNavigator(callback => handler = callback, destination =>
        {
            destinations.Add(destination);
            return Task.CompletedTask;
        });
        navigator.Attach();

        await handler!("unknown_route");

        Assert.That(destinations, Is.EqualTo([$"//{AppShell.HomeRoute}"]));
    }

    [TestCase(NotificationPermissionStatus.Granted, false, false)]
    [TestCase(NotificationPermissionStatus.NotDetermined, false, false)]
    [TestCase(NotificationPermissionStatus.Denied, true, true)]
    [TestCase(NotificationPermissionStatus.Unavailable, false, true)]
    public async Task LoadMapsPermissionStatusToSettingsPresentation(
        NotificationPermissionStatus permission, bool showSettings, bool showWarning)
    {
        var store = new MemoryRuleStore();
        var testPermission = new TestPermission(permission);
        var manager = CreateManager(store, testPermission);
        var viewModel = new NotificationsViewModel(
            new NotificationStatusService(manager, testPermission),
            new NotificationRulesService(manager, testPermission),
            NSubstitute.Substitute.For<IAppLogger>());

        await viewModel.LoadCommand.ExecuteAsync(null);

        Assert.Multiple(() =>
        {
            Assert.That(viewModel.PermissionMessage, Is.EqualTo(permission switch
            {
                NotificationPermissionStatus.Granted => AppResources.NotificationPermissionGranted,
                NotificationPermissionStatus.NotDetermined => AppResources.NotificationPermissionNotDetermined,
                NotificationPermissionStatus.Denied => AppResources.NotificationPermissionDenied,
                _ => AppResources.NotificationPermissionUnavailable,
            }));
            Assert.That(viewModel.IsSettingsButtonVisible, Is.EqualTo(showSettings));
            Assert.That(viewModel.IsPermissionWarning, Is.EqualTo(showWarning));
        });
    }

    private static NotificationRuleManager CreateManager(MemoryRuleStore store, TestPermission permission) =>
        new(store, permission, new TestTrigger(), new NotificationOptions(() => new NotificationChannelTexts("Notifications", "App alerts")),
            NSubstitute.Substitute.For<IAppLogger>(), new NoOpTelemetry(), new NotificationRuleTypeRegistry([]));

    /// <summary>In-memory rule store used to verify view-model presentation against application services.</summary>
    private sealed class MemoryRuleStore : INotificationRuleStore
    {
        private readonly List<NotificationRuleRecord> _rules = [];
        public IReadOnlyList<NotificationRuleRecord> GetAll() => _rules.ToList();
        public void Mutate(Action<List<NotificationRuleRecord>> change) => change(_rules);
    }

    /// <summary>Permission fake returning a fixed native permission state without prompting.</summary>
    private sealed class TestPermission(NotificationPermissionStatus status) : INotificationPermission
    {
        public Task<NotificationPermissionStatus> GetStatusAsync(CancellationToken cancellationToken = default) => Task.FromResult(status);
        public Task<NotificationPermissionStatus> RequestAsync(CancellationToken cancellationToken = default) => Task.FromResult(status);
    }

    /// <summary>Trigger fake tracking start and stop requests in memory.</summary>
    private sealed class TestTrigger : IBackgroundTrigger
    {
        public Task StartAsync(TimeSpan interval, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task StopAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}
