using Microsoft.Extensions.DependencyInjection;

namespace Ccw.Sports.BoxingTrainer.Maui;

/// <summary>
/// Resolves optional Android activity services without assuming MAUI's provider is already available.
/// MainActivity uses this shared helper so startup and lifecycle lookups safely skip missing services.
/// </summary>
public static class AndroidServiceLookup
{
    /// <summary>Returns a registered service, or null when the provider is not available.</summary>
    public static T? GetService<T>(IServiceProvider? services) where T : class => services?.GetService<T>();
}
