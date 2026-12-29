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
    public async Task SelectingHomeChoice_UpdatesTitleAndAllActionsUseSelectedPlan()
    {
        var first = Workout();
        var second = CopyWithId(Workout(warmUp: Round("selected-warmup"), coolDown: Round("selected-cooldown")), "selected-second-workout");
        var choices = new[]
        {
            new Ccw.Sports.BoxingTrainer.Maui.Features.StartWorkout.ViewModels.WorkoutChoice("First", "First summary", first),
            new Ccw.Sports.BoxingTrainer.Maui.Features.StartWorkout.ViewModels.WorkoutChoice("Second", "Second summary", second),
        };
        var closer = new PopupCloser();
        closer.Attach(() => Record("close"));
        var viewModel = new StartWorkoutSheetViewModel("Home", "Initial", first, Ccw.Sports.BoxingTrainer.Domain.UserData.UserPreferences.Default,
            _launcher, _navigation, new Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services.UserPreferencesService(new Ccw.Sports.BoxingTrainer.Tests.Unit.Features.UserData.InMemoryUserPreferencesPort()),
            new WorkoutTexts(), closer, Substitute.For<IAppLogger>(), choices);

        viewModel.SelectedWorkout = choices[1];
        viewModel.IncludeWarmUp = false;
        viewModel.IncludeCoolDown = true;
        await viewModel.StartCommand.ExecuteAsync(null);

        Assert.That(viewModel.Title, Is.EqualTo("Second"));
        var selected = Ccw.Sports.BoxingTrainer.Primitives.Features.Workouts.PureOptionalBlocks.Apply(second, false, true);
        Assert.That(_launcher.Pending, Is.EqualTo(selected));

        var summaryViewModel = CreateHomeChooser(first, choices);
        summaryViewModel.SelectedWorkout = choices[1];
        summaryViewModel.IncludeWarmUp = false;
        summaryViewModel.IncludeCoolDown = true;
        await summaryViewModel.SummaryCommand.ExecuteAsync(null);
        await _navigation.Received(1).NavigateToSummaryAsync(selected);

        var customizeViewModel = CreateHomeChooser(first, choices);
        customizeViewModel.SelectedWorkout = choices[1];
        customizeViewModel.IncludeWarmUp = false;
        customizeViewModel.IncludeCoolDown = true;
        await customizeViewModel.CustomizeCommand.ExecuteAsync(null);
        await _navigation.Received(1).NavigateToCustomizeAsync(selected);
    }

    private StartWorkoutSheetViewModel CreateHomeChooser(
        Ccw.Sports.BoxingTrainer.Domain.Workouts.WorkoutPlan initial,
        IReadOnlyList<Ccw.Sports.BoxingTrainer.Maui.Features.StartWorkout.ViewModels.WorkoutChoice> choices) =>
        new("Home", "Initial", initial, Ccw.Sports.BoxingTrainer.Domain.UserData.UserPreferences.Default,
            _launcher, _navigation, new Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services.UserPreferencesService(new Ccw.Sports.BoxingTrainer.Tests.Unit.Features.UserData.InMemoryUserPreferencesPort()),
            new WorkoutTexts(), new PopupCloser(), Substitute.For<IAppLogger>(), choices);

    private static Ccw.Sports.BoxingTrainer.Domain.Workouts.WorkoutPlan CopyWithId(Ccw.Sports.BoxingTrainer.Domain.Workouts.WorkoutPlan source, string id) =>
        new(id, source.Sport, source.RulesetId, source.Objective, source.SkillLevel, source.TrainingMode, source.Intensity,
            source.Rounds, source.WarmUp, source.CoolDown, source.TemplateId, source.GeneratorVersion, source.RuleSetVersion, source.RandomSeed, source.GeneratedAtUtc);

    [Test]
    public async Task Customize_UsesOptionalChoicesOnlyForHomeChooser()
    {
        var plan = Workout(warmUp: Round("warmup"), coolDown: Round("cooldown"));
        var preferences = Ccw.Sports.BoxingTrainer.Domain.UserData.UserPreferences.Default.WithOptionalBlocks(false, false);
        var choice = new Ccw.Sports.BoxingTrainer.Maui.Features.StartWorkout.ViewModels.WorkoutChoice("Authored", "summary", plan);
        var home = new StartWorkoutSheetViewModel("Home", "summary", plan, preferences, _launcher, _navigation,
            new Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services.UserPreferencesService(new Ccw.Sports.BoxingTrainer.Tests.Unit.Features.UserData.InMemoryUserPreferencesPort()),
            new WorkoutTexts(), new PopupCloser(), Substitute.For<IAppLogger>(), [choice]);

        await home.CustomizeCommand.ExecuteAsync(null);
        await _navigation.Received(1).NavigateToCustomizeAsync(Arg.Is<Ccw.Sports.BoxingTrainer.Domain.Workouts.WorkoutPlan>(value => value.WarmUp == null && value.CoolDown == null && value.Rounds == plan.Rounds));

        var legacy = new StartWorkoutSheetViewModel("Legacy", "summary", plan, preferences, _launcher, _navigation,
            new Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services.UserPreferencesService(new Ccw.Sports.BoxingTrainer.Tests.Unit.Features.UserData.InMemoryUserPreferencesPort()),
            new WorkoutTexts(), new PopupCloser(), Substitute.For<IAppLogger>());
        await legacy.CustomizeCommand.ExecuteAsync(null);
        await _navigation.Received(1).NavigateToCustomizeAsync(plan);
    }

    [Test]
    public void ChooserSummary_DistinguishesSameLengthPlansBySkillLevel()
    {
        var texts = new WorkoutTexts();
        Assert.That(texts.ChooserSummary(Workout(skillLevel: Ccw.Sports.BoxingTrainer.Domain.Workouts.SkillLevel.Beginner)),
            Is.Not.EqualTo(texts.ChooserSummary(Workout(skillLevel: Ccw.Sports.BoxingTrainer.Domain.Workouts.SkillLevel.Advanced))));
    }

    [Test]
    public async Task ReselectingRandomHomeChoice_GeneratesAgainAndFailureCanBeRetried()
    {
        var first = Workout();
        var authored = new Ccw.Sports.BoxingTrainer.Maui.Features.StartWorkout.ViewModels.WorkoutChoice("Authored", "A", first);
        var random = new Ccw.Sports.BoxingTrainer.Maui.Features.StartWorkout.ViewModels.WorkoutChoice("Random", "R", first, IsRandom: true);
        var calls = 0;
        var closer = new PopupCloser();
        var viewModel = new StartWorkoutSheetViewModel("Home", "A", first, Ccw.Sports.BoxingTrainer.Domain.UserData.UserPreferences.Default,
            _launcher, _navigation, new Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services.UserPreferencesService(new Ccw.Sports.BoxingTrainer.Tests.Unit.Features.UserData.InMemoryUserPreferencesPort()),
            new WorkoutTexts(), closer, Substitute.For<IAppLogger>(), [authored, random], () =>
            {
                calls++;
                return calls == 1 ? Task.FromException<Ccw.Sports.BoxingTrainer.Domain.Workouts.WorkoutPlan>(new InvalidOperationException("failed")) : Task.FromResult(Workout());
            });

        viewModel.SelectedWorkout = random;
        await viewModel.SelectionGeneration;
        Assert.That(viewModel.HasGenerationFailed, Is.True);
        await viewModel.RetryGenerationCommand.ExecuteAsync(null);
        Assert.That(calls, Is.EqualTo(2));
        Assert.That(viewModel.HasGenerationFailed, Is.False);
        viewModel.SelectedWorkout = authored;
        viewModel.SelectedWorkout = random;
        await viewModel.SelectionGeneration;
        Assert.That(calls, Is.EqualTo(3));
    }

    [Test]
    public async Task SelectingAuthoredChoiceWhileRandomGenerationIsPendingIgnoresLateResult()
    {
        var authoredPlan = Workout();
        var randomPlan = CopyWithId(Workout(), "late-random");
        var authored = new Ccw.Sports.BoxingTrainer.Maui.Features.StartWorkout.ViewModels.WorkoutChoice("Authored", "A", authoredPlan);
        var random = new Ccw.Sports.BoxingTrainer.Maui.Features.StartWorkout.ViewModels.WorkoutChoice("Random", "R", randomPlan, IsRandom: true);
        var completion = new TaskCompletionSource<Ccw.Sports.BoxingTrainer.Domain.Workouts.WorkoutPlan>(TaskCreationOptions.RunContinuationsAsynchronously);
        var viewModel = new StartWorkoutSheetViewModel("Home", "A", authoredPlan, Ccw.Sports.BoxingTrainer.Domain.UserData.UserPreferences.Default,
            _launcher, _navigation, new Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services.UserPreferencesService(new Ccw.Sports.BoxingTrainer.Tests.Unit.Features.UserData.InMemoryUserPreferencesPort()),
            new WorkoutTexts(), new PopupCloser(), Substitute.For<IAppLogger>(), [authored, random], () => completion.Task);

        viewModel.SelectedWorkout = random;
        Assert.That(viewModel.IsGenerating, Is.True);
        viewModel.SelectedWorkout = authored;
        Assert.That(viewModel.IsGenerating, Is.False);
        completion.SetResult(randomPlan);
        await viewModel.SelectionGeneration;
        await viewModel.StartCommand.ExecuteAsync(null);

        Assert.That(_launcher.Pending?.Id, Is.EqualTo(authoredPlan.Id));
        Assert.That(viewModel.SelectedWorkout, Is.SameAs(authored));
    }

    [Test]
    public async Task ReturningToAuthoredChoiceAfterRandomFailureRestoresActions()
    {
        var plan = Workout();
        var authored = new Ccw.Sports.BoxingTrainer.Maui.Features.StartWorkout.ViewModels.WorkoutChoice("Authored", "A", plan);
        var random = new Ccw.Sports.BoxingTrainer.Maui.Features.StartWorkout.ViewModels.WorkoutChoice("Random", "R", plan, IsRandom: true);
        var viewModel = new StartWorkoutSheetViewModel("Home", "Initial", plan, Ccw.Sports.BoxingTrainer.Domain.UserData.UserPreferences.Default,
            _launcher, _navigation, new Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services.UserPreferencesService(new Ccw.Sports.BoxingTrainer.Tests.Unit.Features.UserData.InMemoryUserPreferencesPort()),
            new WorkoutTexts(), new PopupCloser(), Substitute.For<IAppLogger>(), [authored, random],
            () => Task.FromException<Ccw.Sports.BoxingTrainer.Domain.Workouts.WorkoutPlan>(new InvalidOperationException("failed")));

        viewModel.SelectedWorkout = random;
        await viewModel.SelectionGeneration;
        Assert.That(viewModel.HasGenerationFailed, Is.True);
        viewModel.SelectedWorkout = authored;

        Assert.That(viewModel.HasGenerationFailed, Is.False);
        Assert.That(viewModel.CanUseActions, Is.True);
        Assert.That(viewModel.Title, Is.EqualTo("Authored"));
    }

    [Test]
    public async Task ActionsOnGeneratedRandomChoiceDoNotRegeneratePlan()
    {
        var plan = Workout();
        var authored = new Ccw.Sports.BoxingTrainer.Maui.Features.StartWorkout.ViewModels.WorkoutChoice("Authored", "A", plan);
        var random = new Ccw.Sports.BoxingTrainer.Maui.Features.StartWorkout.ViewModels.WorkoutChoice("Random", "R", plan, IsRandom: true);
        var calls = 0;
        async Task RunAction(Func<StartWorkoutSheetViewModel, Task> action)
        {
            var viewModel = new StartWorkoutSheetViewModel("Home", "Initial", plan, Ccw.Sports.BoxingTrainer.Domain.UserData.UserPreferences.Default,
                _launcher, _navigation, new Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services.UserPreferencesService(new Ccw.Sports.BoxingTrainer.Tests.Unit.Features.UserData.InMemoryUserPreferencesPort()),
                new WorkoutTexts(), new PopupCloser(), Substitute.For<IAppLogger>(), [authored, random], () =>
                {
                    calls++;
                    var generated = CopyWithId(Workout(), $"generated-{calls}");
                    return Task.FromResult(generated);
                });
            viewModel.SelectedWorkout = random;
            await viewModel.SelectionGeneration;
            await action(viewModel);
        }

        await RunAction(viewModel => viewModel.StartCommand.ExecuteAsync(null));
        Assert.That(_launcher.Pending?.Id, Is.EqualTo("generated-1"));
        await RunAction(viewModel => viewModel.SummaryCommand.ExecuteAsync(null));
        await _navigation.Received(1).NavigateToSummaryAsync(Arg.Is<Ccw.Sports.BoxingTrainer.Domain.Workouts.WorkoutPlan>(plan => plan.Id == "generated-2"));
        await RunAction(viewModel => viewModel.CustomizeCommand.ExecuteAsync(null));
        await _navigation.Received(1).NavigateToCustomizeAsync(Arg.Is<Ccw.Sports.BoxingTrainer.Domain.Workouts.WorkoutPlan>(plan => plan.Id == "generated-3"));

        Assert.That(calls, Is.EqualTo(3), "each fresh sheet generates once, and its actions reuse that selected plan");
    }

    [Test]
    public async Task Service_OpensThePopupForTheWorkoutThroughNavigation()
    {
        StartWorkoutSheetViewModel? shown = null;
        _navigation.ShowStartWorkoutSheetAsync(Arg.Do<StartWorkoutSheetViewModel>(vm => shown = vm), Arg.Any<PopupCloser>()).Returns(Task.CompletedTask);
        var preferences = new Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services.UserPreferencesService(new Ccw.Sports.BoxingTrainer.Tests.Unit.Features.UserData.InMemoryUserPreferencesPort());
        var service = TestStartWorkout.CreateSheet(_navigation, _launcher, preferences, new WorkoutTexts(), Substitute.For<IAppLogger>());

        await service.ShowAsync("Technique", "2 rounds · 7 min", Workout());

        Assert.That(shown, Is.Not.Null);
        Assert.That(shown!.Title, Is.EqualTo("Technique"));
        Assert.That(shown.Subtitle, Is.EqualTo("2 rounds · 7 min"));
    }

    [Test]
    public void Service_RejectsMissingArguments()
    {
        var preferences = new Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services.UserPreferencesService(new Ccw.Sports.BoxingTrainer.Tests.Unit.Features.UserData.InMemoryUserPreferencesPort());
        var service = TestStartWorkout.CreateSheet(_navigation, _launcher, preferences, new WorkoutTexts(), Substitute.For<IAppLogger>());

        Assert.Throws<ArgumentException>(() => service.ShowAsync(" ", "x", Workout()));
        Assert.Throws<ArgumentNullException>(() => service.ShowAsync("x", null!, Workout()));
        Assert.Throws<ArgumentNullException>(() => service.ShowAsync("x", "y", null!));
    }
}
