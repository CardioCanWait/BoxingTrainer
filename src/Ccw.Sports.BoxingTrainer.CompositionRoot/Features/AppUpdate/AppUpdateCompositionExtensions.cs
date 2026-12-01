using Ccw.Sports.BoxingTrainer.Adapters.Driven.Features.AppUpdate.Infrastructure;
using Ccw.Sports.BoxingTrainer.Application.Features.AppUpdate;
using Ccw.Sports.BoxingTrainer.Application.Features.AppUpdate.Services;
using Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;
using Ccw.Sports.BoxingTrainer.Primitives.Features.AppUpdate;
using Ccw.Foundation.RemoteConfig;
using Ccw.Foundation.WhatsNew.Feed;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace Ccw.Sports.BoxingTrainer.CompositionRoot;

/// <summary>
/// Wires the "new version" feature: the remotely tunable settings (site address and app name validated on load by <see cref="PureReleaseNotesAddress"/>), the HTTP client whose base address
/// is the app's folder in the shared release notes service, the installed-version and dismissal adapters and <see cref="AppUpdateService"/>. Without an address the client has no base address
/// and the adapter reports "not configured". The store the Update button opens is chosen by the platform composition roots (<see cref="AddAppleStoreListing"/> on iOS); until one registers
/// it, a no-op adapter that opens nothing is used.
/// </summary>
public static class AppUpdateCompositionExtensions
{
    /// <summary>Registers the new-version feature.</summary>
    public static IServiceCollection AddAppUpdate(this IServiceCollection services)
    {
        services.AddRemoteSettings<AppUpdateSettings>("AppUpdate");
        services.AddRemoteSettings<RequiredAppUpdateSettings>("AppUpdate", name: "RequiredAppUpdate");
        services.AddOptions<AppUpdateSettings>()
            .Validate(settings => PureReleaseNotesAddress.Problem(settings.BaseUrl, settings.AppId) is null, "AppUpdate:BaseUrl must be empty or an absolute https address without credentials, query or fragment, and AppUpdate:AppId a kebab-case name.");

        // Foundation's feed client serves both the update check (through the port) and the What's new history.
        services.TryAddSingleton<ReleaseNotesFeedCache>();
        services.AddHttpClient<IReleaseNotesFeed, ReleaseNotesFeed>()
            .ConfigureHttpClient((provider, client) =>
            {
                var settings = provider.GetRequiredService<IOptions<AppUpdateSettings>>().Value;
                client.BaseAddress = PureReleaseNotesAddress.BaseAddress(settings.BaseUrl, settings.AppId);
                client.Timeout = TimeSpan.FromSeconds(15);
            });

        services.AddTransient<IReleaseNotesPort, ReleaseNotesAdapter>();

        services.AddSingleton<IInstalledVersionPort, InstalledVersionAdapter>();
        services.AddSingleton<IUpdateDismissalPort, SettingsUpdateDismissalAdapter>();
        services.TryAddSingleton<IStoreListingPort, NoOpStoreListingAdapter>();
        services.TryAddSingleton<IStoreUpdateAvailabilityPort, NoOpStoreUpdateAvailabilityAdapter>();
        services.AddSingleton(provider => new AppUpdateService(
            provider.GetRequiredService<IInstalledVersionPort>(),
            provider.GetRequiredService<IReleaseNotesPort>(),
            provider.GetRequiredService<IStoreListingPort>(),
            provider.GetRequiredService<IStoreUpdateAvailabilityPort>(),
            provider.GetRequiredService<IUpdateDismissalPort>(),
            () => provider.GetRequiredService<IOptionsMonitor<RequiredAppUpdateSettings>>().Get("RequiredAppUpdate")));
        return services;
    }

    /// <summary>
    /// Registers the Update button's Apple App Store target, replacing the no-op default. The App Store id comes from <see cref="AppUpdateSettings.AppleAppId"/>.
    /// </summary>
    public static IServiceCollection AddAppleStoreListing(this IServiceCollection services)
    {
        services.AddSingleton<IStoreListingPort>(provider =>
        {
            var settings = provider.GetRequiredService<IOptions<AppUpdateSettings>>().Value;
            return new StoreListingAdapter(settings.AppleAppId);
        });
        return services;
    }
}
