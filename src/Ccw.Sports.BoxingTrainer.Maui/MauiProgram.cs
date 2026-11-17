using Ccw.Sports.BoxingTrainer.Maui.Features.Widgets;
using Ccw.Sports.BoxingTrainer.CompositionRoot;
using Ccw.Sports.BoxingTrainer.Maui.Composition;
using Ccw.Sports.BoxingTrainer.Maui.Features.Navigation.ViewModels;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Monetization;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Navigation;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Privacy;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Notifications;
using Ccw.Sports.BoxingTrainer.Maui.Features.Notifications.Views;
using Ccw.Sports.BoxingTrainer.Maui.Features.Notifications.ViewModels;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Prompts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Notifications;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Diagnostics;
using Ccw.Foundation;
using Ccw.Foundation.Ads;
using Ccw.Foundation.Consent;
using Ccw.Foundation.DevConsole;
using Ccw.Foundation.Language;
using Ccw.Foundation.Logging;
using Ccw.Foundation.Logging.Abstractions;
using Ccw.Foundation.Maui.Logging;
using Ccw.Foundation.Review;
using Ccw.Foundation.Telemetry;
using Ccw.Foundation.WhatsNew;
using Ccw.Foundation.Notifications;
using CommunityToolkit.Maui;
using Shiny;
using Microsoft.Extensions.DependencyInjection;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Language;
using System.Globalization;
using System.Runtime.Versioning;

namespace Ccw.Sports.BoxingTrainer.Maui;

/// <summary>
/// Wires the MAUI head to the shared composition root and supplies the app-specific
/// platform providers and head-level UI services built on top of Foundation.
/// </summary>
public static partial class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .UseShiny()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("Inter-Regular.ttf", "InterRegular");
                fonts.AddFont("Inter-Medium.ttf", "InterMedium");
                fonts.AddFont("Inter-SemiBold.ttf", "InterSemiBold");
                fonts.AddFont("Inter-Bold.ttf", "InterBold");
                fonts.AddFont("BarlowCondensed-SemiBoldItalic.ttf", "DisplaySemiBold");
                fonts.AddFont("BarlowCondensed-BoldItalic.ttf", "DisplayBold");
                fonts.AddFont("AppIcons.ttf", "AppIcons");
            });

        if (ShouldInitializeMauiCommunityToolkit())
        {
            builder.UseMauiCommunityToolkit();
        }

        ConfigurePlatformWorkarounds(builder);

        // The environment (dev/prod) is selected per build by CcwEnvironment as platform resources, so the platform
        // head resolves it; heads that do not resolve one report an explicit "unspecified", never an implicit prod.
        var environmentName = BuildFlavor.EnvironmentUnspecified;
        ResolveEnvironmentName(ref environmentName);

        builder.AddDevConsole(
            new DevConsoleOptions(
                reviewInfoProvider: CompositionExtensions.CreateDevConsoleReviewInfoProvider(),
                storeFlavor: BuildFlavor.Store,
                adsMode: BuildFlavor.AdsMode));

        builder.Services.AddFoundationAndLanguageServices(environmentName);

        // Telemetry/consent providers replace Foundation's NoOps, so they must be registered
        // after AddFoundation and before the platform providers.
        // App Check is independent of ads and telemetry: any build that can attest sends tokens to the backend. It goes first because on iOS
        // it must install its provider before the first Firebase feature configures Firebase.
        ConfigureAppCheck(builder);
        ConfigureTelemetry(builder);
        builder.Services.AddProviderPromptOptions();

        // The platform-specific partial (Platforms/*/MauiProgram.*.cs) implements
        // this by calling the static root selected by the SDK platform folder and project reference.
        RegisterPlatformProviders(builder.Services);

        builder.Services.AddAppHeadServices();

        // Runs Foundation's startup sequence (consent, then telemetry and ad SDK initialization).
        builder.UseFoundationStartup();

        var app = builder.Build();
        GlobalExceptionLogger.Register(app.Services.GetRequiredService<IAppLogger>());
        return app;
    }

    [SupportedOSPlatformGuard("android21.0")]
    [SupportedOSPlatformGuard("ios15.0")]
    [SupportedOSPlatformGuard("maccatalyst15.0")]
    [SupportedOSPlatformGuard("windows10.0.17763")]
    private static bool ShouldInitializeMauiCommunityToolkit()
    {
        // Keep the literal toolkit call in CreateMauiApp so MCT001 can see it.
        // We use a runtime guard instead of #if because this app also compiles a
        // plain net10.0 compatibility leg so architecture tests can load the MAUI
        // head without requiring mobile SDK assumptions.
        return OperatingSystem.IsAndroidVersionAtLeast(21) ||
               OperatingSystem.IsIOSVersionAtLeast(15) ||
               OperatingSystem.IsMacCatalystVersionAtLeast(15) ||
               OperatingSystem.IsWindowsVersionAtLeast(10, 0, 17763);
    }

    static partial void ConfigurePlatformWorkarounds(MauiAppBuilder builder);

    /// <summary>
    /// Implemented by platform heads that ship a per-environment (CcwEnvironment Dev/Prod) configuration. Replaces the
    /// explicit default with the environment name of the running build; heads without per-environment configuration
    /// (the plain net10.0 leg) leave the default untouched.
    /// </summary>
    static partial void ResolveEnvironmentName(ref string environmentName);

    /// <summary>
    /// Implemented per platform in <c>Platforms/*/MauiProgram.*.cs</c>. Installs the Firebase App Check provider
    /// (Play Integrity on Android, App Attest on iOS, Debug on dev/test builds).
    /// </summary>
    static partial void ConfigureAppCheck(MauiAppBuilder builder);

    /// <summary>
    /// Implemented per platform in <c>Platforms/*/MauiProgram.*.cs</c>. Registers the Firebase
    /// telemetry, UMP consent and Firebase Remote Config providers that replace the NoOps left by
    /// <see cref="FoundationCompositionExtensions.AddFoundation"/>; a no-op where unsupported
    /// (those builds keep Foundation's NoOp remote config source, so every setting uses its in-code default).
    /// </summary>
    static partial void ConfigureTelemetry(MauiAppBuilder builder);

    /// <summary>
    /// Implemented per platform in <c>Platforms/*/MauiProgram.*.cs</c>. Overrides the NoOp
    /// registrations that <see cref="FoundationCompositionExtensions.AddFoundation"/> leaves in
    /// place for store- and platform-specific features (review provider, ad provider).
    /// </summary>
    static partial void RegisterPlatformProviders(IServiceCollection services);
}
