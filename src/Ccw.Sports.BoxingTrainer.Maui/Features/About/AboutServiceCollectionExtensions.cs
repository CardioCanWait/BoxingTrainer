using Ccw.Sports.BoxingTrainer.Maui.Features.About.ViewModels;
using Ccw.Sports.BoxingTrainer.Maui.Features.About.Views;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.About;
using Microsoft.Extensions.DependencyInjection;

namespace Ccw.Sports.BoxingTrainer.Maui.Features.About;

/// <summary>Registers the About &amp; Privacy page, its view model and the service that supplies its facts.</summary>
public static class AboutServiceCollectionExtensions
{
    /// <summary>Adds the About &amp; Privacy page and its dependencies.</summary>
    public static IServiceCollection AddAboutUi(this IServiceCollection services)
    {
        services.AddSingleton<AboutService>();
        services.AddTransient<AboutPrivacyViewModel>();
        services.AddTransient<AboutPrivacyPage>();
        return services;
    }
}
