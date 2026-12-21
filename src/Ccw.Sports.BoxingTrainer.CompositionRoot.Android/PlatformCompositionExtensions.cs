using Ccw.Sports.BoxingTrainer.Application.Features.AppUpdate;
using Ccw.Sports.BoxingTrainer.CompositionRoot;
using Ccw.Sports.BoxingTrainer.Primitives.Features.AppUpdate;
using Ccw.Sports.BoxingTrainer.Maui.Android.Features.Audio;
using Ccw.Sports.BoxingTrainer.Maui.Android.Features.Notifications;
using Ccw.Sports.BoxingTrainer.Maui.Android.Features.Platform;
using Ccw.Sports.BoxingTrainer.Maui.Android.Features.Platform.Handlers;
using Ccw.Sports.BoxingTrainer.Maui.Android.Features.Widgets.Infrastructure;
using Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;
using Ccw.Sports.BoxingTrainer.Ports.Contracts.Driving;
using Ccw.Foundation.Ads;
using Ccw.Foundation.Logging.Abstractions;
using Ccw.Foundation.Notifications;
#if !CCW_STORE_HUAWEI
using Ccw.Foundation.Notifications.Shiny;
#endif
using Ccw.Foundation.Notifications.Shiny.Android;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Handlers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Maui.Hosting;

namespace Ccw.Sports.BoxingTrainer.CompositionRoot.Android;

/// <summary>
/// Wires native providers and MAUI handlers for this platform after Foundation's
/// shared defaults, preserving the app's store and advertising build selections.
/// </summary>
public static class PlatformCompositionExtensions
{
    public static void ConfigurePlatformHandlers(MauiAppBuilder builder)
    {
        AndroidWindowConfiguration.Configure(builder);
#if CCW_STORE_HUAWEI
        AndroidNotificationLifecycle.Configure(builder);
#endif
        WidgetPreviewPublisher.PublishInBackground(global::Android.App.Application.Context);

        ToolbarHandler.Mapper.ReplaceMapping<Toolbar, IToolbarHandler>(
            nameof(Toolbar.BackButtonVisible),
            static (handler, toolbar) => AndroidToolbarMappings.MapBackButtonSafely(handler, toolbar));

        ToolbarHandler.Mapper.ReplaceMapping<Toolbar, IToolbarHandler>(
            nameof(Toolbar.BackButtonTitle),
            static (handler, toolbar) => AndroidToolbarMappings.MapBackButtonSafely(handler, toolbar));

        builder.ConfigureMauiHandlers(handlers =>
        {
            handlers.AddHandler<Button, SafeButtonHandler>();
            handlers.AddHandler<Shell, SafeShellRenderer>();
#if CCW_ADS_ADMOB && (CCW_STORE_GOOGLE || CCW_STORE_SAMSUNG)
            Ccw.Foundation.Ads.AdMob.Android.AdMobBannerMauiExtensions.UseAdMobBanners(handlers);
#elif CCW_ADS_HUAWEI
            Ccw.Foundation.Ads.Huawei.HuaweiBannerMauiExtensions.UseHuaweiAdBanners(handlers);
#elif CCW_ADS_DISABLED
            Ccw.Foundation.Ads.Maui.Android.NoOpAdBannerMauiExtensions.UseNoOpAdBanners(handlers);
#endif
        });
    }

    /// <summary>Name of the build environment (dev or prod) selected by CcwEnvironment, read from the Android resources shipped with this build.</summary>
    public static string GetEnvironmentName()
        => Configuration.AndroidStringResources.Get("ccw_environment_name");

    /// <summary>
    /// Configures Firebase App Check with the platform provider (Play Integrity on builds with Google Play services, Debug on dev/test builds).
    /// Called before any Firebase feature starts up.
    /// </summary>
    public static void ConfigureAppCheck(MauiAppBuilder builder)
    {
#if CCW_STORE_GOOGLE || CCW_STORE_SAMSUNG
        Ccw.Foundation.AppCheck.Firebase.Android.FirebaseAppCheckCompositionExtensions.AddFirebaseAppCheck(builder);
#endif
    }

    public static void ConfigureTelemetry(MauiAppBuilder builder)
    {
#if CCW_ADS_ADMOB && (CCW_STORE_GOOGLE || CCW_STORE_SAMSUNG)
        Ccw.Foundation.Telemetry.Firebase.Android.FirebaseTelemetryCompositionExtensions.AddFirebaseTelemetry(builder);
        Ccw.Foundation.Consent.Ump.Android.UmpCompositionExtensions.AddUmpConsent(builder.Services);
        Ccw.Foundation.RemoteConfig.Firebase.Android.FirebaseRemoteConfigCompositionExtensions.AddFirebaseRemoteConfig(builder);
#elif CCW_STORE_HUAWEI
#if CCW_ADS_HUAWEI
        AddHuaweiConsent(builder.Services);
        // Crash reporting through Sentry (HUAWEI Analytics and AGC Crash are closed to new apps); started only after the user accepts the notice above.
        Ccw.Foundation.Telemetry.Sentry.Android.SentryTelemetryCompositionExtensions.AddSentryTelemetry(
            builder,
            new Ccw.Foundation.Telemetry.Sentry.SentryTelemetryOptions(Configuration.SentryDsnAsset.Read, GetEnvironmentName()));
#endif
        Ccw.Foundation.RemoteConfig.Huawei.Android.HuaweiRemoteConfigCompositionExtensions.AddHuaweiRemoteConfig(builder);
#endif
    }

#if CCW_ADS_HUAWEI && CCW_STORE_HUAWEI
    /// <summary>
    /// Replaces the NoOp consent provider with the in-app Huawei Ads notice followed by the crash report (Sentry) notice. The notice texts come from the shared head
    /// (registered under <see cref="ConsentNoticeKeys.HuaweiAds"/> and <see cref="ConsentNoticeKeys.HuaweiTelemetry"/>) and are read each time a notice is shown, so they follow
    /// the app language; the region comes from the device, not from the app language.
    /// </summary>
    private static void AddHuaweiConsent(IServiceCollection services)
    {
        // Lets the single first-launch privacy notice of the head store both answers under the keys the Huawei provider reads.
        services.AddKeyedSingleton<Action<bool, bool>>(ConsentNoticeKeys.HuaweiConsentChoicesWriter, (sp, _) =>
        {
            var settings = sp.GetRequiredService<Ccw.Foundation.Abstractions.ISettings>();
            return (personalized, crashReports) =>
            {
                settings.SetString(
                    Ccw.Foundation.Consent.Huawei.HuaweiConsentSettingsKeys.AdsChoice,
                    personalized ? Ccw.Foundation.Consent.Huawei.HuaweiConsentSettingsKeys.Granted : Ccw.Foundation.Consent.Huawei.HuaweiConsentSettingsKeys.Denied);
                settings.SetString(
                    Ccw.Foundation.Consent.Huawei.HuaweiConsentSettingsKeys.TelemetryChoice,
                    crashReports ? Ccw.Foundation.Consent.Huawei.HuaweiConsentSettingsKeys.Granted : Ccw.Foundation.Consent.Huawei.HuaweiConsentSettingsKeys.Denied);
            };
        });
        services.AddSingleton<Ccw.Foundation.Consent.IConsentProvider>(sp =>
        {
            var texts = sp.GetRequiredKeyedService<Func<Ccw.Foundation.Consent.ConsentPromptTexts>>(ConsentNoticeKeys.HuaweiAds);
            var telemetryTexts = sp.GetRequiredKeyedService<Func<Ccw.Foundation.Consent.ConsentPromptTexts>>(ConsentNoticeKeys.HuaweiTelemetry);
            var choicesPrompt = sp.GetRequiredKeyedService<Func<(bool AdsPersonalized, bool CrashReports), Task<(bool AdsPersonalized, bool CrashReports)?>>>(ConsentNoticeKeys.HuaweiPrivacyChoicesPrompt);
            return new Ccw.Foundation.Consent.Huawei.HuaweiConsentProvider(
                sp.GetRequiredService<Ccw.Foundation.Abstractions.ISettings>(),
                sp.GetRequiredService<Ccw.Foundation.UserPromptCoordination.IAlertDisplay>(),
                sp.GetRequiredService<IAppLogger>(),
                () =>
                {
                    var notice = texts();
                    return new Ccw.Foundation.Consent.Huawei.HuaweiConsentTexts(notice.Title, notice.Message, notice.AllowButton, notice.DenyButton);
                },
                Ccw.Foundation.Consent.Huawei.Android.AndroidDeviceRegion.Get,
                // The notice waits for the first-launch privacy policy prompt (alerts stay unavailable until the user agrees), which the user may take a while to read.
                noticeWaitTimeout: TimeSpan.FromMinutes(10),
                telemetryTextsProvider: () =>
                {
                    var notice = telemetryTexts();
                    return new Ccw.Foundation.Consent.Huawei.HuaweiTelemetryConsentTexts(notice.Title, notice.Message, notice.AllowButton, notice.DenyButton);
                },
                // Privacy settings shows one combined screen instead of the ads and crash data notices one after the other.
                privacyChoicesPrompt: async (current, _) =>
                {
                    var chosen = await choicesPrompt((current.AdsPersonalized, current.TelemetryAllowed)).ConfigureAwait(false);
                    return chosen is null ? null : new Ccw.Foundation.Consent.Huawei.HuaweiPrivacyChoices(chosen.Value.AdsPersonalized, chosen.Value.CrashReports);
                });
        });
    }
#endif

    public static void AddPlatformProviders(IServiceCollection services)
    {
        AddReview(services);
        AddStoreListing(services);
        AddStoreUpdateAvailability(services);
        AddAds(services);
        // Select presentation independently from the GMS-free Shiny.Jobs WorkManager trigger.
#if CCW_STORE_HUAWEI
        services.AddSingleton<INotificationPermission, AndroidNotificationPermissionAdapter>();
        services.AddSingleton<INotificationPresenter, AndroidNotificationPresenterAdapter>();
#else
        services.AddShinyNotificationPresentation();
#endif
        services.AddAndroidNotificationTrigger();
        AddWidgets(services);
        AddAudio(services);
    }

    /// <summary>
    /// Registers the Android audio output: the MediaPlayer-based player with may-duck audio focus and the foreground-service session that keeps
    /// workout speech alive with the screen off. The audio manifest port and the scheduler are registered by the workout engine's wiring.
    /// </summary>
    private static void AddAudio(IServiceCollection services)
    {
        services.AddSingleton<IAudioPlayerPort, AndroidAudioPlayerAdapter>();
        services.AddSingleton<IAudioSessionPort, AndroidAudioSessionAdapter>();
        services.AddSingleton<IAppTaskRemovalPort, AndroidAppTaskRemovalAdapter>();
    }

    /// <summary>
    /// Replaces the shared no-op widget ports with the Android adapters: pinning a widget from the widgets page and redrawing placed widgets
    /// after the style changed. Registered with AddSingleton so the Android adapters win over the TryAdd no-ops of the shared composition root.
    /// </summary>
    private static void AddWidgets(IServiceCollection services)
    {
        services.AddSingleton<IWidgetPinPort, AndroidWidgetPinAdapter>();
        services.AddSingleton<IWidgetUpdaterPort, AndroidWidgetUpdaterAdapter>();
    }

    /// <summary>Selects the store the Update button opens: the installer's store, with the store flavor of the build as the fallback.</summary>
    private static void AddStoreListing(IServiceCollection services)
    {
#if CCW_STORE_GOOGLE
        AddAndroidStoreListing(services, "google");
#elif CCW_STORE_SAMSUNG
        AddAndroidStoreListing(services, "samsung");
#elif CCW_STORE_HUAWEI
        AddAndroidStoreListing(services, "huawei");
#endif
    }

    private static void AddStoreUpdateAvailability(IServiceCollection services)
    {
#if CCW_STORE_GOOGLE
        AddAndroidStoreUpdateAvailability(services, "google");
#elif CCW_STORE_SAMSUNG
        AddAndroidStoreUpdateAvailability(services, "samsung");
#elif CCW_STORE_HUAWEI
        AddAndroidStoreUpdateAvailability(services, "huawei");
#endif
    }

    /// <summary>
    /// Registers the Update button's target: the store the app was installed from (see <see cref="AndroidStoreListingAdapter"/>), with the store of this build flavor as the fallback.
    /// It replaces the no-op default of the shared composition root.
    /// </summary>
    private static void AddAndroidStoreListing(IServiceCollection services, string flavorStore) =>
        services.AddSingleton<IStoreListingPort>(provider =>
            new AndroidStoreListingAdapter(flavorStore, provider.GetRequiredService<IOptions<AppUpdateSettings>>().Value.AppGalleryAppId));

    private static void AddAndroidStoreUpdateAvailability(IServiceCollection services, string flavorStore) =>
        services.AddSingleton<IStoreUpdateAvailabilityPort>(provider =>
        {
            var settings = provider.GetRequiredService<IOptionsMonitor<RequiredAppUpdateSettings>>();
            return new AndroidStoreUpdateAvailabilityAdapter(
                flavorStore,
                () =>
                {
                    var requiredSettings = settings.Get("RequiredAppUpdate");
                    return (requiredSettings.SamsungRequiredVersion, requiredSettings.SamsungRequiredVersionCode);
                });
        });

    private static void AddReview(IServiceCollection services)
    {
#if CCW_STORE_GOOGLE
        Ccw.Foundation.Review.GoogleReviewCompositionExtensions.AddGoogleReview(services);
#elif CCW_STORE_SAMSUNG
        Ccw.Foundation.Review.Samsung.SamsungReviewCompositionExtensions.AddSamsungReview(services);
#elif CCW_STORE_HUAWEI
        Ccw.Foundation.Review.Huawei.Android.HuaweiReviewAndroidCompositionExtensions.AddHuaweiAppGalleryReview(services);
#endif
    }

    private static void AddAds(IServiceCollection services)
    {
#if CCW_ADS_DISABLED
        services.AddNoOpAds();
#else

#if CCW_ADS_ADMOB && (CCW_STORE_GOOGLE || CCW_STORE_SAMSUNG)
        Ccw.Foundation.Ads.AdMob.Android.AdMobCompositionExtensions.AddAdMobAds(services,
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
#elif CCW_ADS_HUAWEI
        Ccw.Foundation.Ads.Huawei.HuaweiAdsCompositionExtensions.AddHuaweiAds(services,
            new Ccw.Foundation.Ads.Huawei.HuaweiAdsConfiguration(
                Configuration.HuaweiAdsIds.AppId,
                InterstitialUnitIds: new Dictionary<string, string>
                {
                    [Ccw.Sports.BoxingTrainer.CompositionRoot.AdSlots.Support] = Configuration.HuaweiAdsIds.Interstitial
                },
                TagForChildProtection: false,
                TagForUnderAgeOfPromise: false));
#endif
#endif
    }
}
