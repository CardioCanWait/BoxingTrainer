using System.Runtime.CompilerServices;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Support;
using Ccw.Foundation.Abstractions;
using Ccw.Sports.BoxingTrainer.Adapters.Driven.Features.UserData.Infrastructure;
using Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NSubstitute;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Startup;

/// <summary>
/// THE ONE PLACE where the container composition test stands in for what only the MAUI runtime can provide. Everything done
/// here replaces a registration or host service that cannot be created outside a running MAUI app. Every other registration
/// is the app's real one: do not add a double for a service just because it fails to resolve, because a failure may be the
/// circular dependency this test exists to catch. The doubles are:
/// <list type="bullet">
/// <item>the services <c>MauiApp.CreateBuilder()</c> registers itself (logging);</item>
/// <item><see cref="ISettings"/>, whose real implementation reads the platform preferences;</item>
/// <item>the audio ports, which only the Android and iOS composition roots register (there is no platform-neutral implementation);</item>
/// <item>the user-data folder (<see cref="UserDataStorageLocation"/>), which the real app takes from the MAUI file system;</item>
/// <item>the curated-workout cache port, which the real composition builds on the MAUI file system folder;</item>
/// <item>every view (pages, shell, controls): XAML cannot load outside the MAUI runtime, so a view resolves to an uninitialized
/// instance, after its constructor dependencies have been resolved from the container, which keeps the view's dependency edges in the check.</item>
/// </list>
/// Platform providers (Android and iOS composition roots) are not part of the platform-neutral composition and are not registered.
/// </summary>
public static class ContainerTestDoubles
{
    /// <summary>Adds the host services and replaces (removing the app's own registration of the same service first, since every registration is resolved) the runtime-only registrations with doubles. Call it after the app's own registrations.</summary>
    public static IServiceCollection AddMauiRuntimeDoubles(this IServiceCollection services)
    {
        // Registered by MauiApp.CreateBuilder() in the real app.
        services.AddLogging();

        // The real ISettings (MauiSettings) reads the platform preferences, which do not exist outside the MAUI runtime.
        services.RemoveAll<ISettings>();
        services.AddSingleton<ISettings>(new InMemorySettings());

        // Registered only by the platform composition roots (AndroidAudioPlayerAdapter, IosAudioPlayerAdapter and the session adapters).
        services.RemoveAll<IAudioPlayerPort>();
        services.AddSingleton(Substitute.For<IAudioPlayerPort>());
        services.RemoveAll<IAudioSessionPort>();
        services.AddSingleton(Substitute.For<IAudioSessionPort>());

        services.RemoveAll<UserDataStorageLocation>();
        services.AddSingleton(new UserDataStorageLocation(Path.Combine(Path.GetTempPath(), "container-composition-test")));

        services.RemoveAll<ICuratedWorkoutCachePort>();
        services.AddSingleton(Substitute.For<ICuratedWorkoutCachePort>());

        ReplaceViews(services);
        return services;
    }

    private static void ReplaceViews(IServiceCollection services)
    {
        for (var i = 0; i < services.Count; i++)
        {
            var descriptor = services[i];
            var viewType = descriptor.ImplementationType ?? descriptor.ServiceType;
            if (descriptor.IsKeyedService || !typeof(Microsoft.Maui.Controls.Element).IsAssignableFrom(viewType))
            {
                continue;
            }

            services[i] = new ServiceDescriptor(descriptor.ServiceType, provider => CreateViewStandIn(provider, viewType), descriptor.Lifetime);
        }
    }

    private static object CreateViewStandIn(IServiceProvider provider, Type viewType)
    {
        var constructor = viewType.GetConstructors().OrderByDescending(c => c.GetParameters().Length).FirstOrDefault();
        foreach (var parameter in constructor?.GetParameters() ?? [])
        {
            // Like Microsoft DI: an optional parameter uses the registered service when there is one.
            if (parameter.HasDefaultValue)
            {
                provider.GetService(parameter.ParameterType);
            }
            else
            {
                provider.GetRequiredService(parameter.ParameterType);
            }
        }

        return RuntimeHelpers.GetUninitializedObject(viewType);
    }
}
