using Ccw.Boxing.BoxingTrainer.Maui.Features.Curated.ViewModels;
using Ccw.Boxing.BoxingTrainer.Maui.Features.Curated.Views;
using Microsoft.Extensions.DependencyInjection;

namespace Ccw.Boxing.BoxingTrainer.Maui.Features.Curated;

/// <summary>Registers the MAUI side of the curated workouts list (page and view model).</summary>
public static class CuratedServiceCollectionExtensions
{
    /// <summary>Adds the curated page and its view model.</summary>
    public static IServiceCollection AddCuratedUi(this IServiceCollection services)
    {
        services.AddTransient<CuratedViewModel>();
        services.AddTransient<CuratedPage>();
        return services;
    }
}
