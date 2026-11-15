using Ccw.Sports.BoxingTrainer.Adapters.Driven.Features.AppCheck.Infrastructure;
using Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Diagnostics;
using Ccw.Foundation.AppCheck;
using Ccw.Foundation.Telemetry;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.AppCheck;

/// <summary>
/// Verifies how <see cref="AppCheckAdapter"/> interacts with Foundation's <see cref="IAppCheckTokenProvider"/>:
/// token retrieval, null handling on failure, timeout capping, caller cancellation preservation,
/// forced refresh quota throttling, and telemetry emission.
/// </summary>
[TestFixture]
public sealed class AppCheckAdapterTests
{
    [Test]
    public async Task The_port_adapter_returns_the_token_of_the_provider()
    {
        var token = await Port(new FakeProvider(AppCheckTokenResult.Success("abc"))).GetTokenAsync();

        Assert.That(token, Is.EqualTo("abc"));
    }

    [Test]
    public async Task The_port_adapter_returns_null_when_the_provider_cannot_attest()
    {
        var notSupportedResult = await Port(new FakeProvider(AppCheckTokenResult.NotSupported)).GetTokenAsync();
        var failureResult = await Port(new FakeProvider(AppCheckTokenResult.Failure("IOException"))).GetTokenAsync();

        Assert.Multiple(() =>
        {
            Assert.That(notSupportedResult, Is.Null);
            Assert.That(failureResult, Is.Null);
        });
    }

    [Test]
    public async Task The_port_adapter_gives_up_on_a_slow_provider()
    {
        var adapter = Port(new HangingProvider(), tokenTimeout: TimeSpan.FromMilliseconds(50));

        Assert.That(await adapter.GetTokenAsync(), Is.Null);
    }

    [Test]
    public void The_port_adapter_lets_caller_cancellation_through()
    {
        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(50));
        var adapter = Port(new HangingProvider(), tokenTimeout: TimeSpan.FromMinutes(1));

        Assert.That(async () => await adapter.GetTokenAsync(false, cts.Token), Throws.InstanceOf<OperationCanceledException>());
    }

    [Test]
    public async Task Unexpected_provider_exception_returns_null_and_reports_telemetry()
    {
        var provider = Substitute.For<IAppCheckTokenProvider>();
        provider.GetTokenAsync(Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns<Task<AppCheckTokenResult>>(_ => throw new InvalidOperationException("crash"));
        var telemetry = Substitute.For<ITelemetry>();
        var adapter = Port(provider, telemetry: telemetry);

        var token = await adapter.GetTokenAsync();

        Assert.That(token, Is.Null);
        telemetry.Received(1).TrackEvent(
            AppTelemetryEvents.AppCheckStatus,
            Arg.Is<IReadOnlyDictionary<string, string>>(d =>
                d[AppTelemetryEvents.Outcome] == AppTelemetryEvents.AppCheckOutcomeUnavailable &&
                d[AppTelemetryEvents.Reason] == nameof(InvalidOperationException)));
    }

    [Test]
    public async Task The_port_adapter_passes_force_refresh_on()
    {
        var provider = new FakeProvider(AppCheckTokenResult.Success("abc"));
        await Port(provider).GetTokenAsync(true);

        Assert.That(provider.LastForceRefresh, Is.True);
    }

    [Test]
    public async Task Forced_refreshes_are_throttled_to_protect_quota()
    {
        var provider = new FakeProvider(AppCheckTokenResult.Success("abc"));
        var time = new ManualTime();
        var adapter = Port(provider, time: time);

        await adapter.GetTokenAsync(true);
        Assert.That(provider.ForcedRefreshes, Is.EqualTo(1));

        // Rapid successive forced refresh within interval is blocked
        await adapter.GetTokenAsync(true);
        Assert.That(provider.ForcedRefreshes, Is.EqualTo(1));

        // Advance time past ForcedRefreshInterval (10 minutes)
        time.Advance(AppCheckAdapter.ForcedRefreshInterval + TimeSpan.FromSeconds(1));
        await adapter.GetTokenAsync(true);
        Assert.That(provider.ForcedRefreshes, Is.EqualTo(2));
    }

    [Test]
    public void Note_refused_records_refusal_telemetry()
    {
        var telemetry = Substitute.For<ITelemetry>();
        var adapter = Port(new FakeProvider(AppCheckTokenResult.NotSupported), telemetry: telemetry);

        adapter.NoteRefused();

        telemetry.Received(1).TrackEvent(
            AppTelemetryEvents.AppCheckStatus,
            Arg.Is<IReadOnlyDictionary<string, string>>(d =>
                d[AppTelemetryEvents.Outcome] == AppTelemetryEvents.AppCheckOutcomeRefused &&
                d[AppTelemetryEvents.Reason] == "http_401"));
    }

    [Test]
    public async Task Telemetry_records_token_outcome()
    {
        var telemetry = Substitute.For<ITelemetry>();
        var adapter = Port(new FakeProvider(AppCheckTokenResult.Success("tok")), telemetry: telemetry);

        await adapter.GetTokenAsync();

        telemetry.Received(1).TrackEvent(
            AppTelemetryEvents.AppCheckStatus,
            Arg.Is<IReadOnlyDictionary<string, string>>(d =>
                d[AppTelemetryEvents.Outcome] == AppTelemetryEvents.AppCheckOutcomeToken &&
                d[AppTelemetryEvents.Reason] == "ok"));
    }

    [Test]
    public async Task Telemetry_records_unavailable_outcome_on_timeout()
    {
        var telemetry = Substitute.For<ITelemetry>();
        var adapter = Port(new HangingProvider(), telemetry: telemetry, tokenTimeout: TimeSpan.FromMilliseconds(50));

        await adapter.GetTokenAsync();

        telemetry.Received(1).TrackEvent(
            AppTelemetryEvents.AppCheckStatus,
            Arg.Is<IReadOnlyDictionary<string, string>>(d =>
                d[AppTelemetryEvents.Outcome] == AppTelemetryEvents.AppCheckOutcomeUnavailable &&
                d[AppTelemetryEvents.Reason] == "timeout"));
    }

    private static AppCheckAdapter Port(IAppCheckTokenProvider provider, ITelemetry? telemetry = null, TimeSpan? tokenTimeout = null, TimeProvider? time = null) =>
        new(provider, NullLogger<AppCheckAdapter>.Instance, telemetry ?? Substitute.For<ITelemetry>(), tokenTimeout, time);

    private sealed class ManualTime : TimeProvider
    {
        private DateTimeOffset now = new(2026, 11, 8, 12, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => now;

        public void Advance(TimeSpan by) => now += by;
    }

    private sealed class FakeProvider(AppCheckTokenResult result) : IAppCheckTokenProvider
    {
        public bool LastForceRefresh { get; private set; }

        public int ForcedRefreshes { get; private set; }

        public Task<AppCheckTokenResult> GetTokenAsync(bool forceRefresh = false, CancellationToken cancellationToken = default)
        {
            LastForceRefresh = forceRefresh;
            if (forceRefresh)
                ForcedRefreshes++;
            return Task.FromResult(result);
        }
    }

    private sealed class HangingProvider : IAppCheckTokenProvider
    {
        public async Task<AppCheckTokenResult> GetTokenAsync(bool forceRefresh = false, CancellationToken cancellationToken = default)
        {
            await Task.Delay(Timeout.Infinite, cancellationToken);
            return AppCheckTokenResult.NotSupported;
        }
    }
}
