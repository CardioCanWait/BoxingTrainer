using Ccw.Foundation.Ads;
using Ccw.Foundation.Consent;
using Ccw.Foundation.DevConsole;
using Ccw.Foundation.Language;
using Ccw.Foundation.Logging.Abstractions;
using Ccw.Foundation.Logging;
using Ccw.Foundation.Maui.Logging;
using Ccw.Foundation.Notifications;
using Ccw.Foundation.Review;
using Ccw.Foundation.Telemetry;
using Ccw.Foundation.WhatsNew;
using Ccw.Foundation;
using Ccw.Sports.BoxingTrainer.CompositionRoot;
using Ccw.Sports.BoxingTrainer.Maui.Composition;
using Ccw.Sports.BoxingTrainer.Maui.Features.Navigation.ViewModels;
using Ccw.Sports.BoxingTrainer.Maui.Features.Notifications.ViewModels;
using Ccw.Sports.BoxingTrainer.Maui.Features.Notifications.Views;
using Ccw.Sports.BoxingTrainer.Maui.Features.Widgets;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Language;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Monetization;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Navigation;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Notifications;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Privacy;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Prompts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Diagnostics;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Notifications;
using CommunityToolkit.Maui;
using Microsoft.Extensions.DependencyInjection;
using Shiny;
using System.Globalization;
using System.Runtime.Versioning;

namespace Ccw.Sports.BoxingTrainer.Maui.Composition;

/// <summary>
/// The service-collection part of the app's startup composition, separated from <see cref="MauiProgram.CreateMauiApp"/> so the
/// platform-neutral registrations can be built without a <see cref="MauiApp"/>. <see cref="MauiProgram"/> calls
/// <see cref="AddFoundationAndLanguageServices"/>, then the platform telemetry providers and
/// <see cref="ProviderPromptServiceCollectionExtensions.AddProviderPromptOptions"/>, then the platform providers, then
/// <see cref="AddAppHeadServices"/> (the order matters: platform providers replace Foundation's NoOps and use TryAdd on ours).
/// The container composition unit test calls <see cref="AddPlatformNeutralServices"/>, which runs the same phases without the
/// platform ones, and resolves every registered service to catch circular dependencies before they freeze the app on a device.
/// Anything registered outside these methods (builder-only calls such as the DevConsole or the startup sequence, and platform
/// providers) is not covered by that test.
/// </summary>
public static class AppServiceComposition
{
    /// <summary>Registers the persisted UI language, Foundation and the ad loading indicator. Runs before any platform provider.</summary>
    public static IServiceCollection AddFoundationAndLanguageServices(this IServiceCollection services, string environmentName, bool isFileLoggingEnabled = true)
    {
        // Captured before ApplySaved overwrites the thread cultures, so "system default" stays resolvable.
        services.AddSingleton(new SystemUiCulture(CultureInfo.CurrentUICulture.Name));

        // The language picker opened from the drawer and the DevConsole share one persisted choice; the host callback
        // is the only place that connects that choice to the app's own resources.
        // The texts are read when the picker opens, so they follow the language in effect at that moment.
        services.AddAppLanguage(
            new AppLanguageOptions(
                culture => AppResources.Culture = culture,
                DefaultSupportedLanguages.All,
                () => new LanguagePickerTexts(
                    Title: AppResources.PickLanguageLabel,
                    SearchPlaceholder: AppResources.LanguagePickerSearchPlaceholder,
                    SystemDefault: AppResources.LanguagePickerSystemDefault,
                    CancelButton: AppResources.CancelButton,
                    SavedTitle: AppResources.LanguageSavedTitle,
                    SavedMessage: AppResources.LanguageSavedMessage,
                    OkButton: AppResources.LanguageSavedOk)));

        services.AddFoundation(
            new FoundationOptions(
                logging: new LoggingOptions(isFileLoggingEnabled),
                telemetry: CreateTelemetryOptions(environmentName),
                consentTextsProvider: () => new ConsentPromptTexts(
                    AppResources.TelemetryOptOutTitle,
                    AppResources.TelemetryOptOutMessage,
                    AppResources.TelemetryOptOutAllow,
                    AppResources.TelemetryOptOutDeny)));

        // Native composition roots own SDK providers selected by the platform bootstrap.
        // Registered before the providers so their TryAdd of the no-op indicator keeps ours.
        services.AddSingleton<IAdLoadingIndicator, AdLoadingIndicator>();
        return services;
    }

    /// <summary>Registers the ad placements, the app's own services and the head's UI services. Runs after the platform providers.</summary>
    public static IServiceCollection AddAppHeadServices(this IServiceCollection services)
    {
        AddAdRegistry(services);

        services.AddAppServices();
        services.AddCuratedCatalogFeature();

        // App Head
        services.AddSingleton<AppMenuViewModel>();
        services.AddSingleton<Ccw.Sports.BoxingTrainer.Maui.UiServices.AppUpdate.AppUpdateState>();
        services.AddSingleton<Ccw.Sports.BoxingTrainer.Maui.UiServices.AppUpdate.UpdatePopupCoordinator>();
        services.AddSingleton<AppShell>();
        services.AddSingleton<IAppNavigationService, AppNavigationService>();
        services.AddPresentation();
        AddNotificationServices(services);
        return services;
    }

    /// <summary>
    /// Registers every platform-neutral service in startup order, with no platform providers: what the container composition
    /// unit test builds and resolves. File logging needs the MAUI file system, so the test turns it off here.
    /// </summary>
    public static IServiceCollection AddPlatformNeutralServices(this IServiceCollection services, string environmentName, bool isFileLoggingEnabled)
        => services
            .AddFoundationAndLanguageServices(environmentName, isFileLoggingEnabled)
            .AddProviderPromptOptions()
            .AddAppHeadServices();

    /// <summary>Tags every telemetry event with store flavor, ads mode and build environment.</summary>
    private static TelemetryOptions CreateTelemetryOptions(string environmentName)
        => new(PureTelemetryUserProperties.Create(BuildFlavor.Store, BuildFlavor.AdsMode, environmentName));

    private static void AddNotificationServices(IServiceCollection services)
    {
        services.AddNotifications(new NotificationOptions(AppNotificationTexts.CreateChannelTexts));
        services.AddSingleton<Func<NotificationTexts>>(AppNotificationTexts.Create);
        services.AddTransient<NotificationsPage>();
        services.AddTransient<NotificationsViewModel>();
        services.AddSingleton<NotificationAppLifecycle>();
        services.AddSingleton<NotificationRouteNavigator>();
    }

    /// <summary>
    /// Registers the app's ad placements with Foundation's ad registry so features, developer tools,
    /// and preloading triggers can discover, prepare, and display them.
    /// </summary>
    private static void AddAdRegistry(IServiceCollection services)
    {
#if !CCW_ADS_DISABLED
        services.AddAdRegistry(sp =>
        {
            var adService = sp.GetRequiredService<IAdService>();
            var supportSlot = new AdSlot(Ccw.Sports.BoxingTrainer.CompositionRoot.AdSlots.Support);
#if CCW_ADS_ADMOB
            var workoutCompleteSlot = new AdSlot(Ccw.Sports.BoxingTrainer.CompositionRoot.AdSlots.WorkoutComplete);
#endif
            return [
                new RegisteredAd(
                    new AdPlacement(supportSlot, AdKind.Interstitial),
                    ct => adService.ShowInterstitialOutcomeAsync(supportSlot, ct),
                    () => adService.IsNoAdsMode,
                    ct => adService.PrepareInterstitialAsync(supportSlot, ct)),
#if CCW_ADS_ADMOB
                new RegisteredAd(
                    new AdPlacement(workoutCompleteSlot, AdKind.Interstitial),
                    ct => adService.ShowInterstitialOutcomeAsync(workoutCompleteSlot, ct),
                    () => adService.IsNoAdsMode,
                    ct => adService.PrepareInterstitialAsync(workoutCompleteSlot, ct))
#endif
            ];
        });
#endif
    }
}
