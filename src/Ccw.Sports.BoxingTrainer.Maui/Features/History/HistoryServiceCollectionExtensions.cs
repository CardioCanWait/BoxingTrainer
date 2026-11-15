using Ccw.Sports.BoxingTrainer.Maui.Features.History.ViewModels;
using Ccw.Sports.BoxingTrainer.Maui.Features.History.Views;
using Microsoft.Extensions.DependencyInjection;

namespace Ccw.Sports.BoxingTrainer.Maui.Features.History;

/// <summary>Registers the MAUI side of the history list (page and view model).</summary>
public static class HistoryServiceCollectionExtensions
{
    /// <summary>Adds the history page and its view model.</summary>
    public static IServiceCollection AddHistoryUi(this IServiceCollection services)
    {
        services.AddTransient<HistoryViewModel>();
        services.AddTransient<HistoryPage>();
        return services;
    }
}
