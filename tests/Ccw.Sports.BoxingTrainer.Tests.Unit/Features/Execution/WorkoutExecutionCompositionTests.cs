using Ccw.Foundation.Abstractions;
using Ccw.Sports.BoxingTrainer.Adapters.Driven.Features.UserData.Infrastructure;
using Ccw.Sports.BoxingTrainer.Application.Features.Audio.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Execution.Infrastructure;
using Ccw.Sports.BoxingTrainer.Application.Features.Execution.Services;
using Ccw.Sports.BoxingTrainer.CompositionRoot;
using Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Support;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Execution;

/// <summary>Checks that the shared composition root wires the workout runtime: one shared audio queue and run registry, resolvable services once the platform audio ports exist.</summary>
[TestFixture]
public sealed class WorkoutExecutionCompositionTests
{
    private static ServiceProvider Build(bool withAudioPorts)
    {
        var services = new ServiceCollection();
        services.AddSingleton(Substitute.For<IWorkoutHistoryPort>());
        services.AddSingleton(Substitute.For<IWorkoutCheckpointPort>());
        services.AddSingleton<ISettings>(new InMemorySettings());
        // The engine reads the starting pace, whose file store would otherwise ask the platform for its data folder.
        services.AddSingleton(new UserDataStorageLocation(Path.Combine(Path.GetTempPath(), "bxt55-composition")));
        if (withAudioPorts)
        {
            services.AddSingleton(Substitute.For<IAudioPlayerPort>());
            services.AddSingleton(Substitute.For<IAudioManifestPort>());
        }

        services.AddAppServices();
        return services.BuildServiceProvider();
    }

    [Test]
    public void RuntimeServicesResolveAndShareOneAudioQueueAndOneRegistry()
    {
        using var provider = Build(withAudioPorts: true);

        Assert.That(provider.GetRequiredService<WorkoutExecutionService>(), Is.SameAs(provider.GetRequiredService<WorkoutExecutionService>()));
        Assert.That(provider.GetRequiredService<AudioInstructionService>(), Is.SameAs(provider.GetRequiredService<AudioInstructionService>()));
        Assert.That(provider.GetRequiredService<ActiveWorkoutRegistry>(), Is.SameAs(provider.GetRequiredService<ActiveWorkoutRegistry>()));
        Assert.That(provider.GetRequiredService<VoiceCueStyleService>(), Is.SameAs(provider.GetRequiredService<VoiceCueStyleService>()));
        Assert.That(provider.GetRequiredService<WorkoutControlService>(), Is.Not.Null);
        Assert.That(provider.GetRequiredService<WorkoutRecoveryService>(), Is.Not.Null);
    }

    [Test]
    public void WithoutAPlatformVoiceAdapter_TheRuntimeFailsExplicitlyInsteadOfRunningSilently()
    {
        using var provider = Build(withAudioPorts: false);
        Assert.Throws<InvalidOperationException>(() => provider.GetRequiredService<WorkoutExecutionService>());
    }

    [Test]
    public void TheFileBackedCheckpointPortIsRegisteredByDefault()
    {
        var services = new ServiceCollection();
        services.AddAppServices();
        var descriptor = services.Single(d => d.ServiceType == typeof(IWorkoutCheckpointPort));
        Assert.That(descriptor.ImplementationType, Is.EqualTo(typeof(Ccw.Sports.BoxingTrainer.Adapters.Driven.Features.UserData.Infrastructure.WorkoutCheckpointAdapter)));
        Assert.That(descriptor.Lifetime, Is.EqualTo(ServiceLifetime.Singleton));
    }

    [Test]
    public async Task DefaultManifestPortProvidesTheBundledVoicePack()
    {
        using var provider = Build(withAudioPorts: false);
        var manifest = await provider.GetRequiredService<IAudioManifestPort>().GetManifestAsync(null, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(manifest.VoiceId, Is.EqualTo("drama3-graham-en-us-v1"));
            Assert.That(manifest.Locale, Is.EqualTo("en-US"));
            Assert.That(manifest.Count, Is.EqualTo(228));
        });
    }
}
