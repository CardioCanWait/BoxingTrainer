using Ccw.Foundation.Logging.Abstractions;
using Ccw.Sports.BoxingTrainer.Maui.Features.StartWorkout.ViewModels;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Navigation;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;
using NSubstitute;
using NUnit.Framework;
using static Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Workouts.WorkoutPlanFixtures;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Workouts;

/// <summary>
/// The shared Start Workout pop-up: its view model closes the pop-up and then runs Start, Customize or See Summary on the tapped workout through the same launchers wherever it was opened,
/// and the service every list calls hands a titled view model to navigation.
/// </summary>
[TestFixture]
public sealed class StartWorkoutSheetTests
{
    private IAppNavigationService _navigation = null!;
    private WorkoutLaunchService _launcher = null!;
    private List<string> _calls = null!;

    [SetUp]
    public void SetUp()
    {
        _calls = [];
        _navigation = Substitute.For<IAppNavigationService>();
        _navigation.NavigateToActiveWorkoutAsync().Returns(_ => Record("start"));
        _navigation.NavigateToCustomizeAsync(Arg.Any<Ccw.Sports.BoxingTrainer.Domain.Workouts.WorkoutPlan?>()).Returns(_ => Record("customize"));
        _navigation.NavigateToSummaryAsync(Arg.Any<Ccw.Sports.BoxingTrainer.Domain.Workouts.WorkoutPlan>()).Returns(_ => Record("summary"));
        _launcher = new WorkoutLaunchService(_navigation, new Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services.UserPreferencesService(new Ccw.Sports.BoxingTrainer.Tests.Unit.Features.UserData.InMemoryUserPreferencesPort()), Substitute.For<IAppLogger>());
    }

    private Task Record(string call)
    {
        _calls.Add(call);
        return Task.CompletedTask;
    }

    private StartWorkoutSheetViewModel Create(Ccw.Sports.BoxingTrainer.Domain.Workouts.WorkoutPlan plan)
    {
        var closer = new PopupCloser();
        closer.Attach(() => Record("close"));
        return new StartWorkoutSheetViewModel("Power", "3 rounds · 15 min", plan, Ccw.Sports.BoxingTrainer.Domain.UserData.UserPreferences.Default, _launcher, _navigation, new Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services.UserPreferencesService(new Ccw.Sports.BoxingTrainer.Tests.Unit.Features.UserData.InMemoryUserPreferencesPort()), new WorkoutTexts(), closer, Substitute.For<IAppLogger>());
    }

    [Test]
    public async Task Start_ClosesThePopupThenStartsTheWorkout()
    {
        var plan = Workout();

        await Create(plan).StartCommand.ExecuteAsync(null);

        Assert.That(_calls, Is.EqualTo(new[] { "close", "start" }));
        Assert.That(_launcher.Pending, Is.SameAs(plan));
    }

    [Test]
    public async Task Customize_ClosesThePopupThenOpensCustomizeWithTheWorkout()
    {
        var plan = Workout();

        await Create(plan).CustomizeCommand.ExecuteAsync(null);

        Assert.That(_calls, Is.EqualTo(new[] { "close", "customize" }));
        await _navigation.Received(1).NavigateToCustomizeAsync(plan);
    }

    [Test]
    public async Task Summary_ClosesThePopupThenShowsTheSummaryWithoutStarting()
    {
        var plan = Workout();

        await Create(plan).SummaryCommand.ExecuteAsync(null);

        Assert.That(_calls, Is.EqualTo(new[] { "close", "summary" }));
        await _navigation.Received(1).NavigateToSummaryAsync(plan);
        Assert.That(_launcher.Pending, Is.Null, "showing a summary must not change the workout that would be started");
    }

    [Test]
    public async Task Dismiss_ClosesWithoutDoingAnything()
    {
        await Create(Workout()).DismissCommand.ExecuteAsync(null);

        Assert.That(_calls, Is.EqualTo(new[] { "close" }));
        Assert.That(_launcher.Pending, Is.Null);
        await _navigation.DidNotReceive().NavigateToSummaryAsync(Arg.Any<Ccw.Sports.BoxingTrainer.Domain.Workouts.WorkoutPlan>());
        await _navigation.DidNotReceive().NavigateToCustomizeAsync(Arg.Any<Ccw.Sports.BoxingTrainer.Domain.Workouts.WorkoutPlan?>());
    }

    [Test]
    public async Task DoubleTap_ActsAndClosesOnlyOnce()
    {
        var viewModel = Create(Workout());

        await viewModel.StartCommand.ExecuteAsync(null);
        await viewModel.StartCommand.ExecuteAsync(null);
        await viewModel.DismissCommand.ExecuteAsync(null);
        await viewModel.SummaryCommand.ExecuteAsync(null);

        Assert.That(_calls, Is.EqualTo(new[] { "close", "start" }));
    }

    [Test]
    public async Task Actions_StillRunWhenThereIsNothingToClose()
    {
        var viewModel = new StartWorkoutSheetViewModel("Power", "x", Workout(), Ccw.Sports.BoxingTrainer.Domain.UserData.UserPreferences.Default, _launcher, _navigation, new Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services.UserPreferencesService(new Ccw.Sports.BoxingTrainer.Tests.Unit.Features.UserData.InMemoryUserPreferencesPort()), new WorkoutTexts(), new PopupCloser(), Substitute.For<IAppLogger>());

        await viewModel.StartCommand.ExecuteAsync(null);

        Assert.That(_calls, Is.EqualTo(new[] { "start" }));
    }

    [Test]
    public async Task Closer_ClosesOnlyOnceAViewIsAttached()
    {
        var closer = new PopupCloser();
        await closer.CloseAsync();
        var closed = 0;
        closer.Attach(() =>
        {
            closed++;
            return Task.CompletedTask;
        });

        await closer.CloseAsync();

        Assert.That(closed, Is.EqualTo(1));
        Assert.Throws<ArgumentNullException>(() => closer.Attach(null!));
    }

    [Test]
    public void ViewModel_ExposesTheTitleAndSubtitle()
    {
        var viewModel = Create(Workout());

        Assert.That(viewModel.Title, Is.EqualTo("Power"));
        Assert.That(viewModel.Subtitle, Is.EqualTo("3 rounds · 15 min"));
    }

    [Test]
    public async Task Service_OpensThePopupForTheWorkoutThroughNavigation()
    {
        StartWorkoutSheetViewModel? shown = null;
        _navigation.ShowStartWorkoutSheetAsync(Arg.Do<StartWorkoutSheetViewModel>(vm => shown = vm), Arg.Any<PopupCloser>()).Returns(Task.CompletedTask);
        var service = new StartWorkoutSheetService(_navigation, _launcher, new Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services.UserPreferencesService(new Ccw.Sports.BoxingTrainer.Tests.Unit.Features.UserData.InMemoryUserPreferencesPort()), new WorkoutTexts(), Substitute.For<IAppLogger>());

        await service.ShowAsync("Technique", "2 rounds · 7 min", Workout());

        Assert.That(shown, Is.Not.Null);
        Assert.That(shown!.Title, Is.EqualTo("Technique"));
        Assert.That(shown.Subtitle, Is.EqualTo("2 rounds · 7 min"));
    }

    [Test]
    public void Service_RejectsMissingArguments()
    {
        var service = new StartWorkoutSheetService(_navigation, _launcher, new Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services.UserPreferencesService(new Ccw.Sports.BoxingTrainer.Tests.Unit.Features.UserData.InMemoryUserPreferencesPort()), new WorkoutTexts(), Substitute.For<IAppLogger>());

        Assert.Throws<ArgumentException>(() => service.ShowAsync(" ", "x", Workout()));
        Assert.Throws<ArgumentNullException>(() => service.ShowAsync("x", null!, Workout()));
        Assert.Throws<ArgumentNullException>(() => service.ShowAsync("x", "y", null!));
    }
}
