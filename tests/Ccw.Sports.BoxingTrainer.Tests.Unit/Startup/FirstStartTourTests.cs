using Ccw.Foundation.Abstractions;
using Ccw.Foundation.Language;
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

    [Test]
    public void CreateWindow_OnFirstStart_ShowsTheTourAndBuildsTheShellOnlyWhenItIsDone()
    {
        var settings = Substitute.For<ISettings>();
        var languageService = new AppLanguageService(settings, new AppLanguageOptions(_ => { }, [], () => LanguagePickerTexts.Default));
        var tourSettings = new InMemorySettings();
        var onboarding = new OnboardingService(tourSettings);
        var shells = 0;
        var provider = MauiStartupCompositionTests.CreateServiceProvider(
            () =>
            {
                shells++;
                return MauiStartupCompositionTests.CreateShell(languageService);
            },
            onboarding: onboarding);
        OnboardingPage? tour = null;
        provider.GetService(typeof(OnboardingPage)).Returns(_ => tour = new OnboardingPage(OnboardingTests.CreateTour(tourSettings, onboarding)));
        var app = new App(provider, settings, languageService);

        var window = (Window)((Microsoft.Maui.IApplication)app).CreateWindow(null);
        var first = (Page: window.Page, Shells: shells);
        onboarding.Complete();

        Assert.That(first, Is.EqualTo(((Page?)tour, 0)));
        Assert.That(() => window.Page, Is.InstanceOf<AppShell>().After(2000, 20));
        Assert.That(shells, Is.EqualTo(1));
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
