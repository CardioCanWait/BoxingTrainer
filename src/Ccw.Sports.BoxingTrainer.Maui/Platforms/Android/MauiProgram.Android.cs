using Microsoft.Extensions.DependencyInjection;
using Microsoft.Maui.Hosting;

namespace Ccw.Sports.BoxingTrainer.Maui;

/// <summary>Connects the SDK-selected platform bootstrap to its static composition assembly.</summary>
public static partial class MauiProgram
{
    static partial void ConfigurePlatformWorkarounds(MauiAppBuilder builder)
        => Ccw.Sports.BoxingTrainer.CompositionRoot.Android.PlatformCompositionExtensions.ConfigurePlatformHandlers(builder);

    static partial void ResolveEnvironmentName(ref string environmentName)
        => environmentName = Ccw.Sports.BoxingTrainer.CompositionRoot.Android.PlatformCompositionExtensions.GetEnvironmentName();

    static partial void ConfigureAppCheck(MauiAppBuilder builder)
        => Ccw.Sports.BoxingTrainer.CompositionRoot.Android.PlatformCompositionExtensions.ConfigureAppCheck(builder);

    static partial void ConfigureTelemetry(MauiAppBuilder builder)
        => Ccw.Sports.BoxingTrainer.CompositionRoot.Android.PlatformCompositionExtensions.ConfigureTelemetry(builder);

    static partial void RegisterPlatformProviders(IServiceCollection services)
        => Ccw.Sports.BoxingTrainer.CompositionRoot.Android.PlatformCompositionExtensions.AddPlatformProviders(services);
}
