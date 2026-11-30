using System.Text;
using Ccw.Foundation.Logging.Abstractions;
using Ccw.Sports.BoxingTrainer.Application.Features.Adaptation.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Catalog.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.CuratedCatalog.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.CuratedCatalog.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Favorites.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Favorites.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.History.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Customization.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Home.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Planning.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Recommendations.Services;
using Ccw.Sports.BoxingTrainer.Domain.Planning;
using Ccw.Sports.BoxingTrainer.Domain.Validation;
using Ccw.Sports.BoxingTrainer.Maui.Features.Catalog.ViewModels;
using Ccw.Sports.BoxingTrainer.Maui.Features.Curated.ViewModels;
using Ccw.Sports.BoxingTrainer.Maui.Features.Favorites.ViewModels;
using Ccw.Sports.BoxingTrainer.Maui.Features.Home.ViewModels;
using Ccw.Sports.BoxingTrainer.Maui.Features.StartWorkout.ViewModels;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Navigation;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;
using Ccw.Sports.BoxingTrainer.Primitives.Features.CuratedCatalog;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Adaptation;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.CuratedCatalog;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.UserData;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Support;
using NSubstitute;
using NUnit.Framework;
using static Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Workouts.WorkoutPlanFixtures;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Workouts;

/// <summary>
/// The screens that open the shared Start Workout pop-up: tapping a recommended card, a template, a curated workout or a favorite must show the pop-up for that workout (title and summary line from the
/// row, the plan behind it) and must not start anything by itself, while the home screen's Start button still starts the recommended workout in one tap.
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
        _launcher = new WorkoutLaunchService(_navigation, new Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services.UserPreferencesService(new Ccw.Sports.BoxingTrainer.Tests.Unit.Features.UserData.InMemoryUserPreferencesPort()), Substitute.For<IAppLogger>());
        _sheet = new StartWorkoutSheetService(_navigation, _launcher, new Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services.UserPreferencesService(new Ccw.Sports.BoxingTrainer.Tests.Unit.Features.UserData.InMemoryUserPreferencesPort()), new WorkoutTexts(), Substitute.For<IAppLogger>());
    }

    private HomeViewModel CreateHomeViewModel()
    {
        var recommendations = new RecommendationService(
            Preferences(),
            new FeedbackAdaptationService(new InMemoryTrainingProfilePort(), new InMemoryWorkoutHistoryPort()),
            new WorkoutHistoryService(new InMemoryWorkoutHistoryPort()),
            new CuratedCatalogService(new FakeCatalogSource { Online = false }, new InMemoryCuratedCache()));
        var clock = new MutableClock(DateTimeOffset.UnixEpoch);
        var home = new HomeService(recommendations, Planning(), clock, new CustomWorkoutService(Preferences(), Planning(), clock));
        return new HomeViewModel(home, new WorkoutTexts(), _launcher, _sheet, _navigation, Substitute.For<IAppLogger>());
    }

    private static FavoriteWorkoutsService NewFavorites() => TestFavoriteWorkouts.Service(new InMemoryFavoriteWorkoutsPort(), new MutableClock(DateTimeOffset.UnixEpoch));

    /// <summary>A curated catalog service whose cache holds one downloaded workout, as after a successful sync.</summary>
    private static async Task<CuratedCatalogService> SyncedCuratedCatalogAsync()
    {
        var source = new FakeCatalogSource();
        var curated = new CuratedCatalogService(source, new InMemoryCuratedCache());
        var bytes = CuratedCatalogFixtures.WorkoutBytes();
        var entry = CuratedCatalogFixtures.EntryFor(bytes, "w1", 1, "workouts/w1-v1.json");
        source.Files[entry.Path] = bytes;
        source.Catalog = Encoding.UTF8.GetBytes(PureCuratedCatalogJson.Serialize(new CuratedCatalogManifest(1, [entry])));
        await curated.Handle(new SyncCuratedCatalogCommand());
        return curated;
    }

    private static UserPreferencesService Preferences() => new(new InMemoryUserPreferencesPort());

    private static WorkoutPlanningService Planning() => new(new WorkoutPlanner(), new WorkoutValidator());

    [Test]
    public async Task Home_TappingTheCardOpensThePopupAndTheStartButtonStillStartsInOneTap()
    {
        var viewModel = CreateHomeViewModel();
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
    public async Task Home_LoadsOneGoalCardPerGoalAndTappingOneOpensThePopupForIt()
    {
        var viewModel = CreateHomeViewModel();
        await viewModel.LoadCommand.ExecuteAsync(null);

        Assert.That(viewModel.HasGoalCards, Is.True);
        Assert.That(viewModel.GoalCards, Has.Count.EqualTo(4));
        Assert.That(viewModel.GoalCards.Select(c => (c.Row, c.Column)), Is.EqualTo(new[] { (0, 0), (0, 1), (1, 0), (1, 1) }));
        Assert.That(viewModel.GoalCards.Select(c => c.Image), Is.EqualTo(new[] { "goal_technique.jpg", "goal_coordination.jpg", "goal_high_intensity.jpg", "goal_oxygen.jpg" }));
        Assert.That(viewModel.GoalCards.All(c => c.Title.Length > 0 && c.Description.Length > 0 && c.Summary.Length > 0), Is.True);

        var card = viewModel.GoalCards[2];
        await viewModel.OpenGoalCommand.ExecuteAsync(card);

        Assert.That(_shown, Is.Not.Null);
        Assert.That(_shown!.Title, Is.EqualTo(card.Title));
        Assert.That(_shown.Subtitle, Is.EqualTo(card.Summary));
        Assert.That(card.Title, Is.EqualTo("High intensity"));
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
    public async Task Templates_TappingATemplatePlansItAndOpensThePopupWithoutStartingIt()
    {
        var catalog = new WorkoutCatalogService(Preferences(), Planning(), new MutableClock(DateTimeOffset.UnixEpoch));
        var viewModel = new CatalogViewModel(catalog, new WorkoutTexts(), _sheet, Substitute.For<IAppLogger>());
        await viewModel.LoadCommand.ExecuteAsync(null);
        var entry = viewModel.Sections.First().First();

        await viewModel.OpenTemplateCommand.ExecuteAsync(entry);

        Assert.That(_shown, Is.Not.Null);
        Assert.That(_shown!.Title, Is.EqualTo(entry.Name));
        Assert.That(_shown.Subtitle, Does.StartWith(new WorkoutTexts().SportName(Ccw.Sports.BoxingTrainer.Domain.Workouts.CombatSport.Boxing) + " · "));
        Assert.That(viewModel.HasFailed, Is.False);
        await _navigation.DidNotReceive().NavigateToActiveWorkoutAsync();
        Assert.That(_launcher.Pending, Is.Null);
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
    public async Task Curated_TappingACuratedWorkoutOpensThePopupForIt()
    {
        var viewModel = new CuratedViewModel(new CuratedBrowseService(await SyncedCuratedCatalogAsync(), Preferences()), NewFavorites(), new WorkoutTexts(), _sheet, Substitute.For<IAppLogger>());
        await viewModel.LoadCommand.ExecuteAsync(null);
        var row = viewModel.Rows.Single();

        await viewModel.OpenCommand.ExecuteAsync(row);

        Assert.That(_shown, Is.Not.Null);
        Assert.That(_shown!.Title, Is.EqualTo(row.Title));
        Assert.That(_shown.Subtitle, Is.EqualTo(row.Subtitle));
        await _navigation.DidNotReceive().NavigateToActiveWorkoutAsync();
    }
}
