using System.Globalization;
using Ccw.Sports.BoxingTrainer.Maui;
using Ccw.Sports.BoxingTrainer.Maui.Composition;
using Ccw.Sports.BoxingTrainer.Maui.Features.Navigation.ViewModels;
using Ccw.Sports.BoxingTrainer.Application.Features.CuratedCatalog.Services;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.CuratedCatalog;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Navigation;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.CuratedCatalog;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.AppUpdate;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Privacy;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Notifications;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Onboarding;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Support;
using Ccw.Sports.BoxingTrainer.Application.Features.Notifications.Services;
using Ccw.Foundation.Abstractions;
using Ccw.Foundation.Consent;
using Ccw.Foundation.Language;
using Ccw.Foundation.Logging.Abstractions;
using Ccw.Foundation.Maui.Logging;
using Ccw.Foundation.Notifications;
using Ccw.Foundation.Telemetry;
using NSubstitute;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Startup;

/// <summary>
/// Verifies that the MAUI <see cref="App"/> root accepts its required DI services, clears the legacy
/// language override at startup, applies the saved in-app language, and constructs the main window
/// with the injected <see cref="AppShell"/>.
/// </summary>
[TestFixture]
public sealed class MauiStartupCompositionTests
{
    [Test]
    public void App_ExposesConstructorThatAcceptsServicesSettingsAndLanguageService()
    {
        var constructor = typeof(App).GetConstructor([typeof(IServiceProvider), typeof(ISettings), typeof(AppLanguageService)]);

        Assert.That(constructor, Is.Not.Null);
    }

    [Test]
    public void AppShell_ExposesConstructorAcceptingAppMenuViewModel()
    {
        var constructor = typeof(AppShell).GetConstructor([typeof(AppMenuViewModel)]);

        Assert.That(constructor, Is.Not.Null);
    }

    [Test]
    public void CreateWindow_UsesInjectedAppShellClearsLegacyLanguageOverrideAndAppliesSavedLanguage()
    {
        var settings = Substitute.For<ISettings>();
        settings.GetString(AppLanguageService.SettingsKey, string.Empty).Returns("fr");
        var appliedCulture = (CultureInfo?)null;
        var languageService = new AppLanguageService(
            settings,
            new AppLanguageOptions(
                c => appliedCulture = c,
                [CultureInfo.GetCultureInfo("fr")],
                () => LanguagePickerTexts.Default));
        var menu = new AppMenuViewModel(
            Substitute.For<IAppNavigationService>(),
            Substitute.For<ILanguagePickerLauncher>(),
            languageService,
            new Ccw.Sports.BoxingTrainer.Maui.UiServices.Language.SystemUiCulture("en-US"),
            Substitute.For<IAppLogger>());
        var appShell = new AppShell(menu);

        var serviceProvider = CreateServiceProvider(() => appShell);

        var app = new App(serviceProvider, settings, languageService);
        var window = (Window)((Microsoft.Maui.IApplication)app).CreateWindow(null);
        Assert.That(window, Is.Not.Null);
        Assert.That(window.Page, Is.SameAs(appShell));
        settings.Received(1).Remove(LegacyLanguageOverride.Key);
        Assert.That(appliedCulture, Is.EqualTo(CultureInfo.GetCultureInfo("fr")));
    }

    [Test]
    public void App_AppliesSavedLanguageBeforeAppShellIsConstructed()
    {
        var settings = Substitute.For<ISettings>();
        settings.GetString(AppLanguageService.SettingsKey, string.Empty).Returns("fr");
        var languageService = new AppLanguageService(
            settings,
            new AppLanguageOptions(
                c => AppResources.Culture = c,
                [CultureInfo.GetCultureInfo("fr")],
                () => LanguagePickerTexts.Default));

        AppShell? createdShell = null;
        var serviceProvider = CreateServiceProvider(() =>
        {
            var menu = new AppMenuViewModel(
                Substitute.For<IAppNavigationService>(),
                Substitute.For<ILanguagePickerLauncher>(),
                languageService,
                new Ccw.Sports.BoxingTrainer.Maui.UiServices.Language.SystemUiCulture("en-US"),
                Substitute.For<IAppLogger>());
            createdShell = new AppShell(menu);
            return createdShell;
        });

        var app = new App(serviceProvider, settings, languageService);
        Assert.That(createdShell, Is.Null, "AppShell must not be constructed in App constructor prior to CreateWindow.");
        _ = ((Microsoft.Maui.IApplication)app).CreateWindow(null);

        Assert.That(createdShell, Is.Not.Null);
        Assert.That(AppResources.Culture, Is.EqualTo(CultureInfo.GetCultureInfo("fr")));
        Assert.That(AppResources.LanguageSettingsLink, Is.EqualTo("Langue"));
    }

    [Test]
    public void BuildFlavorAndTelemetryOptOutStrings_AreExplicitlyDefinedForFoundationStartup()
    {
        Assert.Multiple(() =>
        {
            Assert.That(BuildFlavor.EnvironmentUnspecified, Is.EqualTo("unspecified"));
            Assert.That(BuildFlavor.Store, Is.Not.Null.And.Not.Empty);
            Assert.That(BuildFlavor.AdsMode, Is.Not.Null.And.Not.Empty);
            Assert.That(AppResources.TelemetryOptOutTitle, Is.Not.EqualTo(nameof(AppResources.TelemetryOptOutTitle)));
            Assert.That(AppResources.TelemetryOptOutMessage, Is.Not.EqualTo(nameof(AppResources.TelemetryOptOutMessage)));
            Assert.That(AppResources.TelemetryOptOutAllow, Is.Not.EqualTo(nameof(AppResources.TelemetryOptOutAllow)));
            Assert.That(AppResources.TelemetryOptOutDeny, Is.Not.EqualTo(nameof(AppResources.TelemetryOptOutDeny)));
        });
    }

    internal static AppShell CreateShell(AppLanguageService languageService) =>
        new(new AppMenuViewModel(
            Substitute.For<IAppNavigationService>(),
            Substitute.For<ILanguagePickerLauncher>(),
            languageService,
            new Ccw.Sports.BoxingTrainer.Maui.UiServices.Language.SystemUiCulture("en-US"),
            Substitute.For<IAppLogger>()));

    internal static IServiceProvider CreateServiceProvider(Func<AppShell> shellFactory, PrivacyPolicyService? privacyPolicy = null, OnboardingService? onboarding = null, INotificationRuleStore? rules = null)
    {
        var lifecycle = CreateNotificationLifecycle(rules);
        var routeNavigator = CreateRouteNavigator();
        var serviceProvider = Substitute.For<IServiceProvider>();
        serviceProvider.GetService(typeof(AppShell)).Returns(_ => shellFactory());
        serviceProvider.GetService(typeof(NotificationAppLifecycle)).Returns(lifecycle);
        serviceProvider.GetService(typeof(NotificationRouteNavigator)).Returns(routeNavigator);
        serviceProvider.GetService(typeof(UpdatePopupCoordinator)).Returns(CreateUpdatePopupCoordinator());
        serviceProvider.GetService(typeof(CuratedCatalogLaunchSync)).Returns(new CuratedCatalogLaunchSync(
            new CuratedCatalogService(new FakeCatalogSource { Online = false }, new InMemoryCuratedCache()), Substitute.For<IAppLogger>()));
        var policy = privacyPolicy ?? new PrivacyPolicyService(
            Substitute.For<ISettings>(),
            new AppLanguageService(Substitute.For<ISettings>(), new AppLanguageOptions(_ => { }, [], () => LanguagePickerTexts.Default)),
            new Ccw.Sports.BoxingTrainer.Maui.UiServices.Language.SystemUiCulture("en-US"),
            new AppLoggerService(Substitute.For<IAppLogger>()));
        serviceProvider.GetService(typeof(PrivacyPolicyService)).Returns(policy);
        if (onboarding is null)
        {
            var done = new InMemorySettings();
            onboarding = new OnboardingService(done);
            onboarding.Complete();
        }

        serviceProvider.GetService(typeof(OnboardingService)).Returns(onboarding);
        return serviceProvider;
    }

    /// <summary>An update coordinator over inert ports: its check finds no update (the installed version is unknown), so the start-up tests never show the pop-up.</summary>
    private static UpdatePopupCoordinator CreateUpdatePopupCoordinator()
    {
        var installed = Substitute.For<Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven.IInstalledVersionPort>();
        var service = new Ccw.Sports.BoxingTrainer.Application.Features.AppUpdate.Services.AppUpdateService(
            installed,
            Substitute.For<Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven.IReleaseNotesPort>(),
            Substitute.For<Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven.IStoreListingPort>(),
            Substitute.For<Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven.IStoreUpdateAvailabilityPort>(),
            Substitute.For<Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven.IUpdateDismissalPort>(),
            () => new Ccw.Sports.BoxingTrainer.Application.Features.AppUpdate.RequiredAppUpdateSettings());
        return new UpdatePopupCoordinator(new AppUpdateState(service), new AppLoggerService(Substitute.For<IAppLogger>()));
    }

    private static NotificationRouteNavigator CreateRouteNavigator() =>
        new(new NotificationActivationDispatcher(Substitute.For<IAppLogger>(), new NoOpTelemetry()));

    private static NotificationAppLifecycle CreateNotificationLifecycle(INotificationRuleStore? rules)
    {
        var store = rules ?? Substitute.For<INotificationRuleStore>();
        store.GetAll().Returns([]);
        var permission = Substitute.For<INotificationPermission>();
        permission.GetStatusAsync(Arg.Any<CancellationToken>()).Returns(NotificationPermissionStatus.Unavailable);
        permission.RequestAsync(Arg.Any<CancellationToken>()).Returns(NotificationPermissionStatus.Unavailable);
        var trigger = Substitute.For<IBackgroundTrigger>();
        trigger.StartAsync(Arg.Any<TimeSpan>(), Arg.Any<CancellationToken>()).Returns(Task.CompletedTask);
        trigger.StopAsync(Arg.Any<CancellationToken>()).Returns(Task.CompletedTask);
        var logger = Substitute.For<IAppLogger>();
        var manager = new NotificationRuleManager(store, permission, trigger,
            new NotificationOptions(() => new NotificationChannelTexts("Notifications", "App alerts")), logger, new NoOpTelemetry(), new NotificationRuleTypeRegistry([]));
        var engine = new NotificationEngine(store, new NotificationRuleTypeRegistry([]), [], permission,
            Substitute.For<INotificationPresenter>(), Substitute.For<Ccw.Foundation.Abstractions.IClock>(), logger, new NoOpTelemetry());
        return new NotificationAppLifecycle(new NotificationRunService(engine, manager), logger);
    }
}
