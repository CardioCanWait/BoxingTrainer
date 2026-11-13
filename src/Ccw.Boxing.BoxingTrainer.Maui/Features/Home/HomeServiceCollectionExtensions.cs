using Ccw.Boxing.BoxingTrainer.Maui.Features.Home.ViewModels;
using Ccw.Boxing.BoxingTrainer.Maui.Features.Home.Views;
using Microsoft.Extensions.DependencyInjection;

namespace Ccw.Boxing.BoxingTrainer.Maui.Features.Home;

/// <summary>Registers the MAUI side of the home screen (page and view model); kept apart so the bootstrap class stays within its class coupling limit.</summary>
public static class HomeServiceCollectionExtensions
{
    /// <summary>Adds the home page and its view model.</summary>
    public static IServiceCollection AddHomeUi(this IServiceCollection services)
    {
        services.AddTransient<HomeViewModel>();
        services.AddTransient<HomePage>();
        return services;
    }
}
