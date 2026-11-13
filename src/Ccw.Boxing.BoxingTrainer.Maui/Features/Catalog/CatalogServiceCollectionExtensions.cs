using Ccw.Boxing.BoxingTrainer.Maui.Features.Catalog.ViewModels;
using Ccw.Boxing.BoxingTrainer.Maui.Features.Catalog.Views;
using Microsoft.Extensions.DependencyInjection;

namespace Ccw.Boxing.BoxingTrainer.Maui.Features.Catalog;

/// <summary>Registers the MAUI side of the template catalog (page and view model).</summary>
public static class CatalogServiceCollectionExtensions
{
    /// <summary>Adds the catalog page and its view model.</summary>
    public static IServiceCollection AddCatalogUi(this IServiceCollection services)
    {
        services.AddTransient<CatalogViewModel>();
        services.AddTransient<CatalogPage>();
        return services;
    }
}
