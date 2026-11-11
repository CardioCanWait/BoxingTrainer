using Microsoft.Extensions.DependencyInjection;
using Microsoft.Maui.Hosting;

namespace Ccw.Boxing.BoxingTrainer.Maui;

/// <summary>Connects the SDK-selected platform bootstrap to its static composition assembly.</summary>
public static partial class MauiProgram
{
    static partial void ConfigurePlatformWorkarounds(MauiAppBuilder builder)
        => Ccw.Boxing.BoxingTrainer.CompositionRoot.Android.PlatformCompositionExtensions.ConfigurePlatformHandlers(builder);

    static partial void ResolveEnvironmentName(ref string environmentName)
        => environmentName = Ccw.Boxing.BoxingTrainer.CompositionRoot.Android.PlatformCompositionExtensions.GetEnvironmentName();

    static partial void ConfigureAppCheck(MauiAppBuilder builder)
        => Ccw.Boxing.BoxingTrainer.CompositionRoot.Android.PlatformCompositionExtensions.ConfigureAppCheck(builder);

    static partial void ConfigureTelemetry(MauiAppBuilder builder)
        => Ccw.Boxing.BoxingTrainer.CompositionRoot.Android.PlatformCompositionExtensions.ConfigureTelemetry(builder);

    static partial void RegisterPlatformProviders(IServiceCollection services)
        => Ccw.Boxing.BoxingTrainer.CompositionRoot.Android.PlatformCompositionExtensions.AddPlatformProviders(services);
}
