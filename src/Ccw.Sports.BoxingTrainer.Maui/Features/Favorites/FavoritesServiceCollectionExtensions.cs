using Ccw.Sports.BoxingTrainer.Maui.Features.Favorites.ViewModels;
using Ccw.Sports.BoxingTrainer.Maui.Features.Favorites.Views;
using Microsoft.Extensions.DependencyInjection;

namespace Ccw.Sports.BoxingTrainer.Maui.Features.Favorites;

/// <summary>Registers the MAUI side of the favorites list (page and view model).</summary>
public static class FavoritesServiceCollectionExtensions
{
    /// <summary>Adds the favorites page and its view model.</summary>
    public static IServiceCollection AddFavoritesUi(this IServiceCollection services)
    {
        services.AddTransient<FavoritesViewModel>();
        services.AddTransient<FavoritesPage>();
        return services;
    }
}
