using Ccw.Boxing.BoxingTrainer.Application.Features.Notifications;
using Ccw.Boxing.BoxingTrainer.Application.Features.Notifications.Commands;
using Ccw.Boxing.BoxingTrainer.Application.Features.Notifications.Queries;
using Ccw.Boxing.BoxingTrainer.Application.Features.Notifications.Services;
using Ccw.Boxing.BoxingTrainer.Primitives.Features.Notifications;
using Ccw.Foundation.Abstractions;
using Ccw.Foundation.Logging.Abstractions;
using Ccw.Foundation.Notifications;
using Ccw.Foundation.Telemetry;
using NUnit.Framework;

namespace Ccw.Boxing.BoxingTrainer.Tests.Unit.Features.Notifications;

/// <summary>Verifies that rule toggle use cases persist state through Foundation and read permission without fabricating rules.</summary>
[TestFixture]
public sealed class NotificationRulesServiceTests
{
    [Test]
    public async Task ToggleUpdatesSavedRuleAndPermissionIsReturned()
    {
        var store = new MemoryRuleStore();
        store.Mutate(rules => rules.Add(SampleNotificationRuleType.DefaultRule));
        var permission = new TestPermission(NotificationPermissionStatus.Granted);
        var manager = CreateManager(store, permission);
        var service = new NotificationRulesService(manager, permission);

        var status = await service.Handle(new SetSampleNotificationRuleEnabledCommand(true), CancellationToken.None);

        Assert.That(status, Is.EqualTo(NotificationPermissionStatus.Granted));
        Assert.That(store.GetAll().Single().Enabled, Is.True);
    }

    [Test]
    public async Task EnablingSampleRuleCreatesItOnFirstUse()
    {
        var store = new MemoryRuleStore();
        var permission = new TestPermission(NotificationPermissionStatus.Granted);
        var service = new NotificationRulesService(CreateManager(store, permission), permission);

        await service.Handle(new SetSampleNotificationRuleEnabledCommand(true), CancellationToken.None);

        Assert.That(store.GetAll().Single(), Is.EqualTo(new NotificationRuleRecord(
            SampleNotificationRuleType.SampleRuleId, SampleNotificationRuleType.SampleTypeKey, true, "{}")));
    }

    [Test]
    public async Task StatusReportsSampleDisabledWhenItHasNotBeenSaved()
    {
        var store = new MemoryRuleStore();
        var permission = new TestPermission(NotificationPermissionStatus.NotDetermined);
        var service = new NotificationStatusService(CreateManager(store, permission), permission);

        var enabled = await service.Handle(new GetSampleNotificationRuleEnabledQuery(), CancellationToken.None);

        Assert.That(enabled, Is.False);
    }

    [Test]
    public async Task SampleRuleReadsLocalizedTextsForEveryEvaluation()
    {
        var calls = 0;
        var ruleType = new SampleNotificationRuleType(() =>
        {
            calls++;
            return new NotificationTexts("Channel", "Description", $"Title {calls}", $"Body {calls}");
        });

        var first = await ruleType.EvaluateAsync("{}", CancellationToken.None);
        var second = await ruleType.EvaluateAsync("{}", CancellationToken.None);

        Assert.That(first.Message!.Title, Is.EqualTo("Title 1"));
        Assert.That(second.Message!.Body, Is.EqualTo("Body 2"));
        Assert.That(second.Message.Route, Is.EqualTo(Ccw.Boxing.BoxingTrainer.Primitives.Features.Notifications.PureNotificationRoutes.Notifications));
    }

    [Test]
    public async Task RunServiceDelegatesToEngine()
    {
        var store = new MemoryRuleStore();
        var permission = new TestPermission(NotificationPermissionStatus.Granted);
        var manager = CreateManager(store, permission);
        var engine = new NotificationEngine(store, new NotificationRuleTypeRegistry([]), [], permission,
            NSubstitute.Substitute.For<INotificationPresenter>(), NSubstitute.Substitute.For<IClock>(),
            NSubstitute.Substitute.For<IAppLogger>(), new NoOpTelemetry());
        var service = new NotificationRunService(engine, manager);

        await service.Handle(new RunNotificationsCommand(), CancellationToken.None);

        Assert.That(store.GetAll(), Is.Empty);
    }

    private static NotificationRuleManager CreateManager(MemoryRuleStore store, TestPermission permission) =>
        new(store, permission, new TestTrigger(), new NotificationOptions(() => new NotificationChannelTexts("Notifications", "App alerts")),
            NSubstitute.Substitute.For<IAppLogger>(), new NoOpTelemetry(), new NotificationRuleTypeRegistry([]));

    /// <summary>In-memory atomic rule store used to observe manager mutations in focused use-case tests.</summary>
    private sealed class MemoryRuleStore : INotificationRuleStore
    {
        private readonly List<NotificationRuleRecord> _rules = [];
        public IReadOnlyList<NotificationRuleRecord> GetAll() => _rules.ToList();
        public void Mutate(Action<List<NotificationRuleRecord>> change) => change(_rules);
    }

    /// <summary>Permission fake that records whether the app requested a system prompt.</summary>
    private sealed class TestPermission(NotificationPermissionStatus status) : INotificationPermission
    {
        public Task<NotificationPermissionStatus> GetStatusAsync(CancellationToken cancellationToken = default) => Task.FromResult(status);
        public Task<NotificationPermissionStatus> RequestAsync(CancellationToken cancellationToken = default)
        {
            return Task.FromResult(status);
        }
    }

    /// <summary>No-op schedule fake for manager tests that focus on rule persistence.</summary>
    private sealed class TestTrigger : IBackgroundTrigger
    {
        public Task StartAsync(TimeSpan interval, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task StopAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}
