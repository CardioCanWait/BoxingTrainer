using Ccw.Foundation.Ads;
using Ccw.Foundation.Ads.Maui.iOS;
using Ccw.Sports.BoxingTrainer.Maui.iOS.Features.Audio;
using Ccw.Sports.BoxingTrainer.Maui.iOS.Features.Platform;
using Ccw.Sports.BoxingTrainer.Maui.iOS.Features.Widgets.Infrastructure;
using Ccw.Sports.BoxingTrainer.CompositionRoot;
using Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;
using Ccw.Sports.BoxingTrainer.Ports.Contracts.Driving;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Notifications;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Widgets;
using Ccw.Foundation.Notifications.iOS;
using Ccw.Foundation.Notifications.Shiny;
using Ccw.Foundation.Widgets;
using Ccw.Foundation.Widgets.iOS;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Maui.Hosting;

namespace Ccw.Sports.BoxingTrainer.CompositionRoot.iOS;

/// <summary>
/// Wires native providers and MAUI handlers for this platform after Foundation's
/// shared defaults, preserving the app's store and advertising build selections.
/// </summary>
public static class PlatformCompositionExtensions
{
    public static void ConfigurePlatformHandlers(MauiAppBuilder builder)
    {
        builder.ConfigureMauiHandlers(handlers =>
        {
#if CCW_ADS_ADMOB && CCW_STORE_APPLE
            Ccw.Foundation.Ads.AdMob.iOS.AdMobBannerMauiExtensions.UseAdMobBanners(handlers);
#else
            Ccw.Foundation.Ads.Maui.iOS.NoOpAdBannerMauiExtensions.UseNoOpAdBanners(handlers);
#endif
        });
    }

    /// <summary>Resolves the manifest environment for telemetry and developer suppression.</summary>
    public static string GetEnvironmentName() => Configuration.IosBuildConfiguration.GetRequiredString("CcwEnvironment");

    /// <summary>
    /// Configures Firebase App Check with the platform provider (DeviceCheck / App Attest, Debug on dev/test builds).
    /// Called before any Firebase feature starts up.
    /// </summary>
    public static void ConfigureAppCheck(MauiAppBuilder builder)
    {
#if CCW_STORE_APPLE
        Ccw.Foundation.AppCheck.Firebase.iOS.FirebaseAppCheckCompositionExtensions.AddFirebaseAppCheck(builder);
#endif
    }

    public static void ConfigureTelemetry(MauiAppBuilder builder)
    {
#if CCW_ADS_ADMOB && CCW_STORE_APPLE
        Ccw.Foundation.Telemetry.Firebase.iOS.FirebaseTelemetryCompositionExtensions.AddFirebaseTelemetry(builder);
        Ccw.Foundation.Consent.Ump.iOS.UmpCompositionExtensions.AddUmpConsent(builder.Services);
        Ccw.Foundation.RemoteConfig.Firebase.iOS.FirebaseRemoteConfigCompositionExtensions.AddFirebaseRemoteConfig(builder);
#endif
    }

    public static void AddPlatformProviders(IServiceCollection services)
    {
#if CCW_STORE_APPLE
        Ccw.Foundation.Review.Apple.AppleReviewCompositionExtensions.AddAppleReview(services);
#endif
        AddWidgets(services);
        AddAudio(services);
        services.AddAppleStoreListing();
        services.AddSingleton<IStoreUpdateAvailabilityPort, IosStoreUpdateAvailabilityAdapter>();
        AddAds(services);
        services.AddShinyNotificationPresentation();
        services.AddIosNotificationTrigger(new IosBackgroundRefreshOptions(NotificationPlatformIds.IosRefreshTaskIdentifier));
    }

    /// <summary>
    /// Wires the app's widget data through Foundation's widget package, independently of the advertising mode: the App Group storage, the WidgetKit
    /// timeline reloader, the typed snapshot store of the sample widget (with its payload and envelope validation) and the iOS updater that publishes
    /// the saved appearance and the sample state for the Swift extension. Replaces the shared no-op updater. A real app registers one snapshot store per
    /// widget data type here.
    /// </summary>
    private static void AddWidgets(IServiceCollection services)
    {
        services.AddIosWidgetStorage(WidgetStorage.AppGroup);
        services.AddSingleton<IWidgetTimelineReloader, WidgetTimelineReloader>();
        services.AddSingleton<IWidgetSnapshotStore<SampleWidgetSnapshot>>(_ => new AppGroupWidgetSnapshotStore<SampleWidgetSnapshot>(
            new WidgetContainerOptions(WidgetStorage.AppGroup, WidgetStorage.SnapshotFileName),
            WidgetJsonContext.Default.WidgetSnapshotEnvelopeSampleWidgetSnapshot,
            PureSampleWidgetSnapshot.Validate,
            envelope => PureSampleWidgetSnapshot.ValidateEnvelope(envelope.Payload, envelope.SourceRevision, envelope.FetchedAtUtc, envelope.PublishedAtUtc)));
        services.AddSingleton<IosWidgetSettingsWriter>();
        services.AddSingleton<IWidgetUpdaterPort, IosWidgetUpdaterAdapter>();
    }

    /// <summary>
    /// Registers the iOS audio output: one audio session controller that is both the workout audio session and the ducking owner of the AVAudioPlayer-based
    /// player. The audio manifest port and the scheduler are registered by the workout engine's wiring.
    /// </summary>
    private static void AddAudio(IServiceCollection services)
    {
        services.AddSingleton<IosAudioSessionController>();
        services.AddSingleton<IAudioSessionPort>(sp => sp.GetRequiredService<IosAudioSessionController>());
        services.AddSingleton<IAudioPlayerPort, IosAudioPlayerAdapter>();
    }

    private static void AddAds(IServiceCollection services)
    {
#if CCW_ADS_DISABLED
        services.AddNoOpAds();
#else

#if CCW_ADS_ADMOB && CCW_STORE_APPLE
        Ccw.Foundation.Ads.AdMob.iOS.AdMobCompositionExtensions.AddAdMobAds(services,
            new Ccw.Foundation.Ads.AdMob.AdMobConfiguration(
                Configuration.AdMobAdIds.AppId,
                InterstitialUnitIds: new Dictionary<string, string>
                {
                    [Ccw.Sports.BoxingTrainer.CompositionRoot.AdSlots.Support] = Configuration.AdMobAdIds.Interstitial,
                    [Ccw.Sports.BoxingTrainer.CompositionRoot.AdSlots.WorkoutComplete] = Configuration.AdMobAdIds.WorkoutCompleteInterstitial
                },
                BannerUnitIds: new Dictionary<string, string>
                {
                    [Ccw.Sports.BoxingTrainer.CompositionRoot.AdSlots.WorkoutRest] = Configuration.AdMobAdIds.WorkoutRestBanner
                }));
#endif
#endif
    }
}
