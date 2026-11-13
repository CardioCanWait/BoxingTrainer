using Ccw.Boxing.BoxingTrainer.Maui.Features.Customize.ViewModels;
using Ccw.Boxing.BoxingTrainer.Maui.Features.Customize.Views;
using Microsoft.Extensions.DependencyInjection;

namespace Ccw.Boxing.BoxingTrainer.Maui.Features.Customize;

/// <summary>Registers the MAUI side of the customization screen (page and view model).</summary>
public static class CustomizeServiceCollectionExtensions
{
    /// <summary>Adds the customization page and its view model.</summary>
    public static IServiceCollection AddCustomizeUi(this IServiceCollection services)
    {
        services.AddTransient<CustomizeViewModel>();
        services.AddTransient<CustomizePage>();
        return services;
    }
}
