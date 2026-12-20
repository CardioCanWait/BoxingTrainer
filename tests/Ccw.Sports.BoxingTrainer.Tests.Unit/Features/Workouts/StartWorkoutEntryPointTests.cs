using Ccw.Foundation.Logging.Abstractions;
using Ccw.Sports.BoxingTrainer.Application.Features.CuratedCatalog.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Favorites.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Favorites.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Home.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Catalog.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Catalog.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Planning.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services;
using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Domain.Planning;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Domain.Validation;
using Ccw.Sports.BoxingTrainer.Maui.Features.Catalog.ViewModels;
using Ccw.Sports.BoxingTrainer.Maui.Features.Favorites.ViewModels;
using Ccw.Sports.BoxingTrainer.Maui.Features.Home.ViewModels;
using Ccw.Sports.BoxingTrainer.Maui.Features.StartWorkout.ViewModels;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Navigation;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Adaptation;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.CuratedCatalog;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.UserData;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Support;
using NSubstitute;
using NUnit.Framework;
using static Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Workouts.WorkoutPlanFixtures;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Workouts;

/// <summary>
/// The screens that open the shared Start Workout pop-up: tapping a daily Home proposal, template, curated workout or favorite must show the pop-up for that workout (title and summary line from the
/// row, the plan behind it) and must not start anything by itself, while the Home hero's Start button still starts its featured workout in one tap.
/// </summary>
[TestFixture]
public sealed class StartWorkoutEntryPointTests
{
    private IAppNavigationService _navigation = null!;
    private StartWorkoutSheetService _sheet = null!;
    private WorkoutLaunchService _launcher = null!;
    private StartWorkoutSheetViewModel? _shown;

    [SetUp]
    public void SetUp()
    {
        _shown = null;
        _navigation = Substitute.For<IAppNavigationService>();
        _navigation.ShowStartWorkoutSheetAsync(Arg.Do<StartWorkoutSheetViewModel>(vm => _shown = vm), Arg.Any<PopupCloser>()).Returns(Task.CompletedTask);
        (_launcher, _sheet) = TestStartWorkout.Create(_navigation);
    }

    private HomeViewModel CreateHomeViewModel(TimeProvider? time = null)
    {
        var clock = time ?? new MutableClock(DateTimeOffset.UnixEpoch);
        return CreateHomeViewModel(new CuratedCatalogService(new FakeCatalogSource { Online = false }, new InMemoryCuratedCache()), clock);
    }

    private HomeViewModel CreateHomeViewModel(CuratedCatalogService curated, TimeProvider? time = null)
    {
        var clock = time ?? new MutableClock(DateTimeOffset.UnixEpoch);
        var preferences = Preferences();
        var catalog = new WorkoutCatalogService(preferences, Planning(), AdaptationFixtures.Service());
        var proposals = new DailyHomeWorkoutProposalService(curated, catalog, preferences, clock);
        return new HomeViewModel(proposals, new WorkoutTexts(), _launcher, _sheet, _navigation, Substitute.For<IAppLogger>(), time ?? TimeProvider.System);
    }

    private static FavoriteWorkoutsService NewFavorites() => TestFavoriteWorkouts.Service(new InMemoryFavoriteWorkoutsPort(), new MutableClock(DateTimeOffset.UnixEpoch));

    private static UserPreferencesService Preferences() => new(new InMemoryUserPreferencesPort());

    private CatalogViewModel CreateCatalogViewModel(CuratedCatalogService? curatedCatalog = null)
    {
        var preferences = Preferences();
        var catalog = new WorkoutCatalogService(preferences, Planning(), AdaptationFixtures.Service());
        var source = curatedCatalog ?? new CuratedCatalogService(new FakeCatalogSource { Online = false }, new InMemoryCuratedCache());
        var curated = new CuratedBrowseService(source, preferences);
        return new CatalogViewModel(catalog, curated, NewFavorites(), new WorkoutTexts(), _sheet, Substitute.For<IAppLogger>());
    }

    private static WorkoutPlanningService Planning() => new(new WorkoutPlanner(), new WorkoutValidator());

    [Test]
    public async Task Home_TappingTheCardOpensThePopupAndTheStartButtonStillStartsInOneTap()
    {
        var viewModel = CreateHomeViewModel(await TestSyncedCuratedCatalog.CreateAsync());
        await viewModel.LoadCommand.ExecuteAsync(null);

        await viewModel.OpenSheetCommand.ExecuteAsync(null);

        Assert.That(_shown, Is.Not.Null);
        Assert.That(_shown!.Title, Is.EqualTo(viewModel.CardTitle));
        Assert.That(_shown.Subtitle, Is.EqualTo(viewModel.CardSummary));
        await _navigation.DidNotReceive().NavigateToActiveWorkoutAsync();

        await viewModel.StartRecommendedCommand.ExecuteAsync(null);

        await _navigation.Received(1).NavigateToActiveWorkoutAsync();
        Assert.That(_launcher.Pending, Is.Not.Null);
    }

    [Test]
    public async Task Home_LoadsFourDailyCompactCardsAndTappingOneOpensThePopupForIt()
    {
        var viewModel = CreateHomeViewModel(await TestSyncedCuratedCatalog.CreateAsync());
        await viewModel.LoadCommand.ExecuteAsync(null);

        Assert.That(viewModel.HasGoalCards, Is.True);
        Assert.That(viewModel.GoalCards, Has.Count.EqualTo(4));
        Assert.That(viewModel.GoalCards.Select(card => card.Plan.Objective).Distinct(), Is.EquivalentTo(WorkoutFocusCatalog.All));
        Assert.That(viewModel.GoalCards.Select(c => (c.Row, c.Column)), Is.EqualTo(new[] { (0, 0), (0, 1), (1, 0), (1, 1) }));
        Assert.That(viewModel.GoalCards.All(c => !string.IsNullOrWhiteSpace(c.Image)), Is.True);
        Assert.That(viewModel.GoalCards.All(c => c.Title.Length > 0 && c.Description.Length > 0 && c.Summary.Length > 0), Is.True);

        var card = viewModel.GoalCards[2];
        await viewModel.OpenGoalCommand.ExecuteAsync(card);

        Assert.That(_shown, Is.Not.Null);
        Assert.That(_shown!.Title, Is.EqualTo(card.Title));
        Assert.That(_shown.Subtitle, Is.EqualTo(card.Summary));
        Assert.That(card.Title, Is.Not.Empty);
    }

    [Test]
    public async Task Home_OpeningAMissingGoalCardDoesNothing()
    {
        var viewModel = CreateHomeViewModel();
        await viewModel.LoadCommand.ExecuteAsync(null);

        await viewModel.OpenGoalCommand.ExecuteAsync(null);

        Assert.That(_shown, Is.Null);
    }

    [Test]
    public async Task Home_TappingTheCardBeforeAWorkoutIsLoadedDoesNothing()
    {
        var viewModel = CreateHomeViewModel();

        await viewModel.OpenSheetCommand.ExecuteAsync(null);

        Assert.That(_shown, Is.Null);
    }

    [Test]
    public async Task Home_FailedReloadClearsThePreviouslyLoadedHeroAndCards()
    {
        var clock = new SwitchableClock(DateTimeOffset.UnixEpoch);
        var viewModel = CreateHomeViewModel(clock);
        await viewModel.LoadCommand.ExecuteAsync(null);
        Assert.That(viewModel.HasRecommendation, Is.True);
        Assert.That(viewModel.HasGoalCards, Is.True);

        clock.Fail = true;
        await viewModel.LoadCommand.ExecuteAsync(null);

        Assert.That(viewModel.HasFailed, Is.True);
        Assert.That(viewModel.HasRecommendation, Is.False);
        Assert.That(viewModel.CardTitle, Is.Empty);
        Assert.That(viewModel.CardSummary, Is.Empty);
        Assert.That(viewModel.GoalCards, Is.Empty);
        Assert.That(viewModel.HasGoalCards, Is.False);
        await viewModel.StartRecommendedCommand.ExecuteAsync(null);
        Assert.That(_launcher.Pending, Is.Null);
    }

    [Test]
    public async Task Workouts_GenerateButtonUsesItsFocusAndOpensThePopupWithoutStartingIt()
    {
        var viewModel = CreateCatalogViewModel();
        await viewModel.LoadCommand.ExecuteAsync(null);
        var section = viewModel.Sections.First();

        await viewModel.GenerateCommand.ExecuteAsync(section);

        Assert.That(_shown, Is.Not.Null);
        Assert.That(_shown!.Title, Is.EqualTo(section.Heading));
        Assert.That(_shown.Subtitle, Does.StartWith(new WorkoutTexts().SportName(Ccw.Sports.BoxingTrainer.Domain.Workouts.CombatSport.Boxing) + " · "));
        Assert.That(viewModel.HasFailed, Is.False);
        await _navigation.DidNotReceive().NavigateToActiveWorkoutAsync();
        Assert.That(_launcher.Pending, Is.Null);
    }

    [Test]
    public async Task WorkoutCatalog_UsesFocusRestDefaultsAndFreshSeedsForExplicitGeneration()
    {
        var catalog = new WorkoutCatalogService(Preferences(), Planning(), AdaptationFixtures.Service());
        var restByTemplate = new Dictionary<string, TimeSpan>
        {
            ["power-rounds"] = TimeSpan.FromSeconds(90),
            ["aerobic-base"] = TimeSpan.FromSeconds(45),
            ["interval-burner"] = TimeSpan.FromSeconds(30),
            ["technique-basics"] = TimeSpan.FromSeconds(45),
        };

        foreach (var (templateId, expectedRest) in restByTemplate)
        {
            var plan = await catalog.Handle(new PlanTemplateWorkoutQuery(templateId, CombatSport.Boxing, Seed: 4));
            Assert.That(plan.Rounds.Take(plan.Rounds.Length - 1).Select(round => round.RestAfter),
                Has.All.EqualTo(expectedRest), templateId);
        }

        var first = await catalog.Handle(new PlanTemplateWorkoutQuery("technique-basics", CombatSport.Boxing));
        var second = await catalog.Handle(new PlanTemplateWorkoutQuery("technique-basics", CombatSport.Boxing));
        Assert.That(second.RandomSeed, Is.Not.EqualTo(first.RandomSeed));
        Assert.That(second.Id, Is.Not.EqualTo(first.Id));
    }

    [Test]
    public async Task Favorites_TappingAFavoriteOpensThePopupForIt()
    {
        var favorites = NewFavorites();
        await favorites.Handle(new SaveFavoriteWorkoutCommand(Workout(), "My favorite"));
        var viewModel = new FavoritesViewModel(favorites, new WorkoutTexts(), _sheet, Substitute.For<IAppLogger>());
        await viewModel.LoadCommand.ExecuteAsync(null);
        var row = viewModel.Rows.Single();

        await viewModel.OpenCommand.ExecuteAsync(row);

        Assert.That(_shown, Is.Not.Null);
        Assert.That(_shown!.Title, Is.EqualTo(row.Title));
        Assert.That(_shown.Subtitle, Is.EqualTo(row.Subtitle));
        await _navigation.DidNotReceive().NavigateToActiveWorkoutAsync();
    }

    [Test]
    public async Task Favorite_StartUsesTheSavedPlanAndOptionalBlocksDespiteNewDrawAndPreferences()
    {
        var savedPlan = TestStartWorkout.SavedPlanWithChangedWarmUpDraw();
        var (launcher, sheet) = TestStartWorkout.Create(_navigation, includeWarmUp: false, includeCoolDown: false);
        var favorites = NewFavorites();
        await favorites.Handle(new SaveFavoriteWorkoutCommand(savedPlan, "Saved snapshot"));
        var viewModel = new FavoritesViewModel(favorites, new WorkoutTexts(), sheet, Substitute.For<IAppLogger>());
        await viewModel.LoadCommand.ExecuteAsync(null);
        await viewModel.OpenCommand.ExecuteAsync(viewModel.Rows.Single());

        Assert.Multiple(() =>
        {
            Assert.That(_shown, Is.Not.Null);
            Assert.That(_shown!.IncludeWarmUp, Is.True);
            Assert.That(_shown.IncludeCoolDown, Is.True);
            Assert.That(TestStartWorkout.HasDifferentWarmUpAtDefaultDraw(savedPlan), Is.True);
        });

        await _shown!.StartCommand.ExecuteAsync(null);

        Assert.That(launcher.Pending, Is.EqualTo(savedPlan));
    }

    [Test]
    public async Task Workouts_TappingAnAuthoredWorkoutOpensThePopupForIt()
    {
        var viewModel = CreateCatalogViewModel(await TestSyncedCuratedCatalog.CreateAsync());
        await viewModel.LoadCommand.ExecuteAsync(null);
        var row = viewModel.Sections.SelectMany(section => section.Workouts).Single();

        await viewModel.OpenWorkoutCommand.ExecuteAsync(row);

        Assert.That(_shown, Is.Not.Null);
        Assert.That(_shown!.Title, Is.EqualTo(row.Title));
        Assert.That(_shown.Subtitle, Is.EqualTo(row.Subtitle));
        await _navigation.DidNotReceive().NavigateToActiveWorkoutAsync();
        await _shown.StartCommand.ExecuteAsync(null);
        Assert.That(_launcher.Pending!.Rounds.ToArray(), Is.EqualTo(row.Plan.Rounds.ToArray()),
            "starting an authored row preserves its exact rounds and called combinations");
        await _navigation.Received(1).NavigateToActiveWorkoutAsync();
    }

    /// <summary>A test clock that can make subsequent proposal loads fail through the same TimeProvider boundary used by Home.</summary>
    private sealed class SwitchableClock(DateTimeOffset now) : TimeProvider
    {
        /// <summary>When true, time reads fail so Home exercises its proposal-load error path.</summary>
        public bool Fail { get; set; }

        /// <inheritdoc />
        public override DateTimeOffset GetUtcNow() =>
            Fail ? throw new InvalidOperationException("The test clock is unavailable.") : now;
    }
}
