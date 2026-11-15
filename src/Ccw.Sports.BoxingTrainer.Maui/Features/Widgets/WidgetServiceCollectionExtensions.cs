using Ccw.Sports.BoxingTrainer.Maui.Features.Widgets.ViewModels;
using Ccw.Sports.BoxingTrainer.Maui.Features.Widgets.Views;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Widgets;
using Microsoft.Extensions.DependencyInjection;

namespace Ccw.Sports.BoxingTrainer.Maui.Features.Widgets;

/// <summary>
/// Registers the MAUI side of the widgets feature: the widgets page and its view model, and the widget platform decided once from the device. Called from
/// <see cref="MauiProgram"/>, and kept in its own class so the bootstrap class stays within the class coupling limit. The use cases and platform ports
/// are registered by the shared and platform composition roots.
/// </summary>
public static class WidgetServiceCollectionExtensions
{
    /// <summary>Adds the widgets page, its view model and <see cref="WidgetPlatformInfo"/>.</summary>
    public static IServiceCollection AddWidgetsFeature(this IServiceCollection services)
    {
        services.AddSingleton(new WidgetPlatformInfo(
            IsApple: DeviceInfo.Current.Platform == DevicePlatform.iOS,
            IsAndroid: DeviceInfo.Current.Platform == DevicePlatform.Android));
        services.AddTransient<WidgetSettingsViewModel>();
        services.AddTransient<WidgetSettingsPage>();
        return services;
    }
}
