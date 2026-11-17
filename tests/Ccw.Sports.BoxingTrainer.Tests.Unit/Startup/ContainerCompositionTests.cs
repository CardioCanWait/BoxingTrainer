using Ccw.Sports.BoxingTrainer.Maui.Composition;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Startup;

/// <summary>
/// Builds the platform-neutral part of the app's real service collection and resolves every registered service within a
/// timeout, so a circular dependency (which can hang Microsoft DI instead of throwing) fails here and not at startup on a device.
/// The remaining tests prove the check itself works: a deliberate circular dependency added to the real collection, and a resolution
/// that never finishes, must each make it fail and name the service.
/// </summary>
[TestFixture]
public sealed class ContainerCompositionTests
{
    [Test]
    public void EveryRegisteredService_ResolvesWithoutACircularDependency()
    {
        var services = CreateRealServices();

        var failures = ContainerResolution.FindFailures(services, ContainerResolution.DefaultTimeout);

        Assert.That(failures, Is.Empty, string.Join(Environment.NewLine, failures));
    }

    [Test]
    public void DeliberateCircularDependency_MakesTheCheckFailAndNamesTheService()
    {
        var services = CreateRealServices();
        services.AddSingleton<CycleA>();
        services.AddSingleton<CycleB>();

        var failures = ContainerResolution.FindFailures(services, ContainerResolution.DefaultTimeout);

        Assert.That(failures, Has.Count.GreaterThan(0), "a circular dependency must fail the check");
        Assert.That(string.Join(Environment.NewLine, failures), Does.Contain(nameof(CycleA)).Or.Contain(nameof(CycleB)));
    }

    [Test]
    public void ResolutionThatNeverFinishes_FailsTheCheckWithinTheTimeoutAndNamesTheService()
    {
        using var release = new ManualResetEventSlim();
        var services = CreateRealServices();
        services.AddSingleton(_ =>
        {
            release.Wait();
            return new NeverResolved();
        });

        try
        {
            var failures = ContainerResolution.FindFailures(services, TimeSpan.FromSeconds(1));

            Assert.That(failures, Has.Count.EqualTo(1));
            Assert.That(failures[0], Does.Contain(nameof(NeverResolved)).And.Contain("did not resolve"));
        }
        finally
        {
            release.Set();
        }
    }

    /// <summary>The app's real platform-neutral registrations with the MAUI runtime doubles applied.</summary>
    private static ServiceCollection CreateRealServices()
    {
        var services = new ServiceCollection();
        services.AddPlatformNeutralServices("test", isFileLoggingEnabled: false);
        services.AddMauiRuntimeDoubles();
        return services;
    }

    /// <summary>Half of a deliberate circular dependency.</summary>
    public sealed class CycleA(CycleB other)
    {
        /// <summary>The other half.</summary>
        public CycleB Other { get; } = other;
    }

    /// <summary>The other half of a deliberate circular dependency.</summary>
    public sealed class CycleB(CycleA other)
    {
        /// <summary>The first half.</summary>
        public CycleA Other { get; } = other;
    }

    /// <summary>A service whose factory blocks, standing in for a resolution that deadlocks.</summary>
    public sealed class NeverResolved;
}
