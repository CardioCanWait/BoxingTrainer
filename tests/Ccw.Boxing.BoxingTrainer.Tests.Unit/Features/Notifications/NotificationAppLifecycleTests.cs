using Ccw.Boxing.BoxingTrainer.Application.Features.Notifications.Services;
using Ccw.Boxing.BoxingTrainer.Maui.UiServices.Notifications;
using Ccw.Foundation.Abstractions;
using Ccw.Foundation.Logging.Abstractions;
using Ccw.Foundation.Notifications;
using Ccw.Foundation.Telemetry;
using NUnit.Framework;

namespace Ccw.Boxing.BoxingTrainer.Tests.Unit.Features.Notifications;

/// <summary>Verifies that foreground handling restores scheduling once and throttles rapid repeated activations.</summary>
[TestFixture]
public sealed class NotificationAppLifecycleTests
{
    [Test]
    public async Task FirstForegroundSyncsTriggerAndImmediateRepeatIsThrottled()
    {
        var store = new MemoryRuleStore();
        var permission = new TestPermission();
        var trigger = new TestTrigger();
        var logger = NSubstitute.Substitute.For<IAppLogger>();
        var options = new NotificationOptions(() => new NotificationChannelTexts("Notifications", "App alerts"));
        var manager = new NotificationRuleManager(store, permission, trigger, options, logger, new NoOpTelemetry(), new NotificationRuleTypeRegistry([]));
        var engine = new NotificationEngine(store, new NotificationRuleTypeRegistry([]), [], permission,
            NSubstitute.Substitute.For<INotificationPresenter>(), NSubstitute.Substitute.For<IClock>(), logger, new NoOpTelemetry());
        var time = new MutableTimeProvider(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));
        var lifecycle = new NotificationAppLifecycle(new NotificationRunService(engine, manager), logger, time);

        await lifecycle.HandleForegroundAsync();
        var readsAfterFirstRun = store.ReadCount;
        await lifecycle.HandleForegroundAsync();

        Assert.That(trigger.StopCount, Is.EqualTo(1));
        Assert.That(store.ReadCount, Is.EqualTo(readsAfterFirstRun));

        time.Advance(TimeSpan.FromMinutes(5));
        await lifecycle.HandleForegroundAsync();
        Assert.That(store.ReadCount, Is.EqualTo(readsAfterFirstRun + 1));
    }

    /// <summary>Minimal rule store for a lifecycle test with no configured rules.</summary>
    private sealed class MemoryRuleStore : INotificationRuleStore
    {
        public int ReadCount { get; private set; }
        public IReadOnlyList<NotificationRuleRecord> GetAll()
        {
            ReadCount++;
            return [];
        }
        public void Mutate(Action<List<NotificationRuleRecord>> change) { }
    }

    /// <summary>Returns unavailable permission because an empty rule set never prompts or presents.</summary>
    private sealed class TestPermission : INotificationPermission
    {
        public Task<NotificationPermissionStatus> GetStatusAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(NotificationPermissionStatus.Unavailable);
        public Task<NotificationPermissionStatus> RequestAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(NotificationPermissionStatus.Unavailable);
    }

    /// <summary>Counts trigger stops to verify the initial schedule synchronization occurs once.</summary>
    private sealed class TestTrigger : IBackgroundTrigger
    {
        public int StopCount { get; private set; }
        public Task StartAsync(TimeSpan interval, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task StopAsync(CancellationToken cancellationToken = default)
        {
            StopCount++;
            return Task.CompletedTask;
        }
    }

    /// <summary>Controllable clock used to check the foreground throttle boundary without waiting in real time.</summary>
    private sealed class MutableTimeProvider(DateTimeOffset now) : TimeProvider
    {
        private DateTimeOffset _now = now;
        public override DateTimeOffset GetUtcNow() => _now;
        public void Advance(TimeSpan interval) => _now += interval;
    }
}
