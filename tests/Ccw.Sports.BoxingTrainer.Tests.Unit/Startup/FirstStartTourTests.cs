using Ccw.Foundation;
using Ccw.Foundation.Abstractions;
using Ccw.Foundation.Language;
using Ccw.Foundation.Notifications;
using Ccw.Sports.BoxingTrainer.Maui;
using Ccw.Sports.BoxingTrainer.Maui.Features.TrainingSetup.Views;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Onboarding;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.TrainingSetup;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Support;
using Microsoft.Maui.Dispatching;
using NSubstitute;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Startup;

/// <summary>A first start shows the setup tour as the only page: the shell is built only once the tour is finished or skipped.</summary>
[TestFixture]
public sealed class FirstStartTourTests
{
    // The tour page creates controls that ask for a dispatcher, which a headless test has to supply.
    [SetUp]
    public void SetUp() => DispatcherProvider.SetCurrent(new ImmediateDispatcherProvider());

    [TearDown]
    public void TearDown() => DispatcherProvider.SetCurrent(null);

    private AppLanguageService _language = null!;
    private OnboardingService _onboarding = null!;
    private INotificationRuleStore _rules = null!;
    private IAppStartupSequence _startup = null!;
    private int _shells;

    private App CreateFirstStartApp()
    {
        var settings = Substitute.For<ISettings>();
        _language = new AppLanguageService(settings, new AppLanguageOptions(_ => { }, [], () => LanguagePickerTexts.Default));
        var tourSettings = new InMemorySettings();
        _onboarding = new OnboardingService(tourSettings);
        _rules = Substitute.For<INotificationRuleStore>();
        _rules.GetAll().Returns([]);
        _shells = 0;
        AppShell? shell = null;
        var provider = MauiStartupCompositionTests.CreateServiceProvider(
            () =>
            {
                _shells++;
                return shell ??= MauiStartupCompositionTests.CreateShell(_language);
            },
            onboarding: _onboarding,
            rules: _rules);
        _startup = Substitute.For<IAppStartupSequence>();
        provider.GetService(typeof(IAppStartupSequence)).Returns(_startup);
        provider.GetService(typeof(OnboardingPage)).Returns(_ => new OnboardingPage(OnboardingTests.CreateTour(tourSettings, _onboarding)));
        return new App(provider, settings, _language);
    }

    private static Window CreateWindow(App app) => (Window)((Microsoft.Maui.IApplication)app).CreateWindow(null);

    [Test]
    public void CreateWindow_OnFirstStart_ShowsTheTourAndBuildsTheShellOnlyWhenItIsDone()
    {
        var window = CreateWindow(CreateFirstStartApp());
        var first = (Tour: window.Page is OnboardingPage, Shells: _shells, Checked: _rules.ReceivedCalls().Count());
        var startedEarly = _startup.ReceivedCalls().Any();

        _onboarding.Complete();

        Assert.That(first, Is.EqualTo((true, 0, 0)));
        Assert.That(() => window.Page, Is.InstanceOf<AppShell>().After(2000, 20));
        Assert.That(_shells, Is.EqualTo(1));
        // The window was on screen before the notification hooks existed, so the foreground check runs at once.
        Assert.That(() => _rules.ReceivedCalls().Count(), Is.GreaterThan(0).After(2000, 20));
        // Foundation's startup call is repeated once the shell exists, so that it can attach its screen tracking.
        Assert.That(startedEarly, Is.False);
        Assert.That(() => _startup.ReceivedCalls().Count(), Is.EqualTo(1).After(2000, 20));
    }

    [Test]
    public async Task AWindowRecreatedDuringTheTour_AloneGetsTheShell()
    {
        var app = CreateFirstStartApp();
        var old = CreateWindow(app);
        var current = CreateWindow(app);

        _onboarding.Complete();

        Assert.That(() => current.Page, Is.InstanceOf<AppShell>().After(2000, 20));
        await Task.Delay(100);
        Assert.That(old.Page, Is.InstanceOf<OnboardingPage>());
        Assert.That(_shells, Is.EqualTo(1));
    }

    /// <summary>Gives every thread a dispatcher that runs work at once.</summary>
    private sealed class ImmediateDispatcherProvider : IDispatcherProvider
    {
        private readonly IDispatcher _dispatcher = ImmediateDispatcher();

        public IDispatcher GetForCurrentThread() => _dispatcher;

        private static IDispatcher ImmediateDispatcher()
        {
            var dispatcher = Substitute.For<IDispatcher>();
            dispatcher.IsDispatchRequired.Returns(false);
            dispatcher.Dispatch(Arg.Any<Action>()).Returns(call =>
            {
                call.Arg<Action>()();
                return true;
            });
            return dispatcher;
        }
    }
}
