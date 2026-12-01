using Ccw.Sports.BoxingTrainer.Adapters.Driven.Features.AppUpdate.Infrastructure;
using Ccw.Sports.BoxingTrainer.Application.Features.AppUpdate;
using Ccw.Sports.BoxingTrainer.Application.Features.AppUpdate.Services;
using Ccw.Sports.BoxingTrainer.CompositionRoot;
using Ccw.Sports.BoxingTrainer.Domain.Features.AppUpdate;
using Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Support;
using Ccw.Sports.BoxingTrainer.Primitives.Features.AppUpdate;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.AppUpdate;

/// <summary>
/// Verifies the small pieces around the update check: the dismissed version survives in settings (and an unreadable value means "nothing dismissed"), the no-op store opens nothing,
/// and the wiring: the deployed site and app name are the defaults, a valid configuration becomes the client's base address (the app's folder), an invalid one falls back to the
/// defaults, an empty site switches the feature off, and a platform root can replace the no-op store.
/// </summary>
[TestFixture]
public sealed class UpdateStorageAndWiringTests
{
    [Test]
    public void The_dismissed_version_is_stored_as_text_and_read_back()
    {
        var settings = new InMemorySettings();
        var adapter = new SettingsUpdateDismissalAdapter(settings);

        Assert.That(adapter.GetDismissedVersion(), Is.Null);

        adapter.SetDismissedVersion(new AppVersion(1, 30, 18116));

        Assert.Multiple(() =>
        {
            Assert.That(settings.GetString(SettingsUpdateDismissalAdapter.Key, string.Empty), Is.EqualTo("1.30.18116"));
            Assert.That(new SettingsUpdateDismissalAdapter(settings).GetDismissedVersion(), Is.EqualTo(new AppVersion(1, 30, 18116)));
        });
    }

    [TestCase("garbage")]
    [TestCase("1.2")]
    [TestCase("")]
    public void An_unreadable_stored_value_means_nothing_was_dismissed(string stored)
    {
        var settings = new InMemorySettings();
        settings.SetString(SettingsUpdateDismissalAdapter.Key, stored);

        Assert.That(new SettingsUpdateDismissalAdapter(settings).GetDismissedVersion(), Is.Null);
    }

    [Test]
    public async Task The_no_op_store_opens_nothing()
    {
        Assert.That(await new NoOpStoreListingAdapter().OpenAppListingAsync(), Is.False);
    }

    [Test]
    public void Apple_store_registration_uses_the_Apple_store_listing_adapter()
    {
        var services = new ServiceCollection();
        services.AddSingleton<Ccw.Foundation.Abstractions.ISettings>(new InMemorySettings());
        services.AddSingleton<IConfiguration>(new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>()).Build());
        services.AddAppUpdate();
        services.AddAppleStoreListing();
        using var provider = services.BuildServiceProvider();

        Assert.That(provider.GetRequiredService<IStoreListingPort>(), Is.TypeOf<StoreListingAdapter>());
    }

    [Test]
    public void Without_any_configuration_the_deployed_site_and_app_name_are_used()
    {
        using var provider = Services(new Dictionary<string, string?>());

        var settings = provider.GetRequiredService<IOptions<AppUpdateSettings>>().Value;
        Assert.Multiple(() =>
        {
            Assert.That(settings.BaseUrl, Is.EqualTo(AppUpdateSettings.DefaultBaseUrl));
            Assert.That(settings.AppId, Is.EqualTo(PureReleaseNotesAddress.AppIdFromAppKey("BoxingTrainer")));
            Assert.That(AppUpdateSettings.DefaultBaseUrl, Is.EqualTo("https://cardiocanwait-releasenotes.pages.dev/"));
            Assert.That(ClientBaseAddress(provider), Is.EqualTo(new Uri($"https://cardiocanwait-releasenotes.pages.dev/apps/{PureReleaseNotesAddress.AppIdFromAppKey("BoxingTrainer")}/")));
        });
    }

    [Test]
    public void A_valid_configuration_becomes_the_apps_folder_as_the_clients_base_address()
    {
        using var provider = Services(new Dictionary<string, string?> { ["AppUpdate:BaseUrl"] = "https://notes.example", ["AppUpdate:AppId"] = "boxing-trainer" });

        Assert.That(ClientBaseAddress(provider), Is.EqualTo(new Uri("https://notes.example/apps/boxing-trainer/")));
    }

    [Test]
    public void A_required_version_is_loaded_from_remote_configuration()
    {
        using var provider = Services(new Dictionary<string, string?> { ["AppUpdate:RequiredVersion"] = "1.42.0" });

        Assert.That(provider.GetRequiredService<IOptionsMonitor<RequiredAppUpdateSettings>>().Get("RequiredAppUpdate").RequiredVersion, Is.EqualTo("1.42.0"));
    }

    [Test]
    public void An_invalid_release_notes_address_does_not_disable_the_required_version()
    {
        using var provider = Services(new Dictionary<string, string?>
        {
            ["AppUpdate:BaseUrl"] = "http://notes.example/",
            ["AppUpdate:RequiredVersion"] = "1.42.0"
        });

        var releaseSettings = provider.GetRequiredService<IOptions<AppUpdateSettings>>().Value;
        var requiredSettings = provider.GetRequiredService<IOptionsMonitor<RequiredAppUpdateSettings>>().Get("RequiredAppUpdate");
        Assert.Multiple(() =>
        {
            Assert.That(releaseSettings.BaseUrl, Is.EqualTo(AppUpdateSettings.DefaultBaseUrl));
            Assert.That(requiredSettings.RequiredVersion, Is.EqualTo("1.42.0"));
            Assert.That(provider.GetRequiredService<AppUpdateService>(), Is.Not.Null);
        });
    }

    [TestCase("http://notes.example/", "app-ccw")]
    [TestCase("https://notes.example/", "Not Kebab")]
    public void An_invalid_configuration_falls_back_to_the_defaults_as_a_whole(string baseUrl, string appId)
    {
        using var provider = Services(new Dictionary<string, string?> { ["AppUpdate:BaseUrl"] = baseUrl, ["AppUpdate:AppId"] = appId });

        var settings = provider.GetRequiredService<IOptions<AppUpdateSettings>>().Value;
        Assert.Multiple(() =>
        {
            Assert.That(settings.BaseUrl, Is.EqualTo(AppUpdateSettings.DefaultBaseUrl));
            Assert.That(settings.AppId, Is.EqualTo(AppUpdateSettings.DefaultAppId));
        });
    }

    [Test]
    public void An_empty_site_means_not_configured_and_no_base_address()
    {
        using var provider = Services(new Dictionary<string, string?> { ["AppUpdate:BaseUrl"] = "" });

        Assert.That(ClientBaseAddress(provider), Is.Null);
    }

    [Test]
    public void The_update_service_is_resolvable_and_a_platform_root_replaces_the_no_op_store()
    {
        using var defaults = Services(new Dictionary<string, string?>());
        Assert.That(defaults.GetRequiredService<IStoreListingPort>(), Is.TypeOf<NoOpStoreListingAdapter>());
        Assert.That(defaults.GetRequiredService<AppUpdateService>(), Is.Not.Null);

        var replacing = new ServiceCollection();
        replacing.AddSingleton<IStoreListingPort>(new FixedStore());
        using var replaced = Services(new Dictionary<string, string?>(), replacing);
        Assert.That(replaced.GetRequiredService<IStoreListingPort>(), Is.TypeOf<FixedStore>());
    }

    private static Uri? ClientBaseAddress(ServiceProvider provider) =>
        provider.GetRequiredService<IHttpClientFactory>().CreateClient(typeof(Ccw.Foundation.WhatsNew.Feed.IReleaseNotesFeed).Name).BaseAddress;

    private static ServiceProvider Services(Dictionary<string, string?> configuration, IServiceCollection? services = null)
    {
        services ??= new ServiceCollection();
        services.AddSingleton<Ccw.Foundation.Abstractions.ISettings>(new InMemorySettings());
        services.AddSingleton<IConfiguration>(new ConfigurationBuilder().AddInMemoryCollection(configuration).Build());
        services.AddAppUpdate();
        return services.BuildServiceProvider();
    }

    private sealed class FixedStore : IStoreListingPort
    {
        public Task<bool> OpenAppListingAsync(CancellationToken cancellationToken = default) => Task.FromResult(true);
    }
}
