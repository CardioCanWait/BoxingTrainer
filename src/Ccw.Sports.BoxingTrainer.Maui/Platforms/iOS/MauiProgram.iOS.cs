using Ccw.Foundation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Maui.Hosting;
using Microsoft.Maui.LifecycleEvents;

namespace Ccw.Sports.BoxingTrainer.Maui;

/// <summary>Connects the SDK-selected platform bootstrap to its static composition assembly.</summary>
public static partial class MauiProgram
{
    static partial void ConfigurePlatformWorkarounds(MauiAppBuilder builder)
    {
        Ccw.Sports.BoxingTrainer.CompositionRoot.iOS.PlatformCompositionExtensions.ConfigurePlatformHandlers(builder);

        // With UIKit scenes iOS reports activation to the scene, so Foundation's hook on the application delegate no longer fires: start its
        // (idempotent) startup sequence from the scene instead.
        builder.ConfigureLifecycleEvents(events => events.AddiOS(ios => ios.SceneOnActivated(scene =>
            _ = IPlatformApplication.Current?.Services.GetService<IAppStartupSequence>()?.StartAsync())));
    }

    static partial void ResolveEnvironmentName(ref string environmentName)
        => environmentName = Ccw.Sports.BoxingTrainer.CompositionRoot.iOS.PlatformCompositionExtensions.GetEnvironmentName();

    static partial void ConfigureAppCheck(MauiAppBuilder builder)
        => Ccw.Sports.BoxingTrainer.CompositionRoot.iOS.PlatformCompositionExtensions.ConfigureAppCheck(builder);

    static partial void ConfigureTelemetry(MauiAppBuilder builder)
        => Ccw.Sports.BoxingTrainer.CompositionRoot.iOS.PlatformCompositionExtensions.ConfigureTelemetry(builder);

    static partial void RegisterPlatformProviders(IServiceCollection services)
        => Ccw.Sports.BoxingTrainer.CompositionRoot.iOS.PlatformCompositionExtensions.AddPlatformProviders(services);
}
