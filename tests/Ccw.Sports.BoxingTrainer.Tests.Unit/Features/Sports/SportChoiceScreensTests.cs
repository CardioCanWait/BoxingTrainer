using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Adaptation;
using System.Globalization;
using Ccw.Foundation.Logging.Abstractions;
using Ccw.Sports.BoxingTrainer.Application.Features.Catalog.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.CuratedCatalog.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Favorites.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Planning.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services;
using Ccw.Sports.BoxingTrainer.Domain.Planning;
using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Domain.Validation;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Maui;
using Ccw.Sports.BoxingTrainer.Maui.Features.Catalog.ViewModels;
using Ccw.Sports.BoxingTrainer.Maui.Features.StartWorkout.ViewModels;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Navigation;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Workouts;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.CuratedCatalog;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.UserData;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Support;
using NSubstitute;
using NUnit.Framework;
using static Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Workouts.WorkoutPlanFixtures;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Sports;

/// <summary>What the screens show for the sports the user trains: the template sport switch and the summary lines that name the sport.</summary>
[TestFixture]
public sealed class SportChoiceScreensTests
{
    private InMemoryUserPreferencesPort _store = null!;
    private GatedUserPreferencesPort _gate = null!;
    private UserPreferencesService _preferences = null!;
    private StartWorkoutSheetService _sheet = null!;
    private StartWorkoutSheetViewModel? _shown;

    [SetUp]
    public void SetUp()
    {
        AppResources.Culture = CultureInfo.GetCultureInfo("en");
        _store = new InMemoryUserPreferencesPort();
        _gate = new GatedUserPreferencesPort(_store);
        _preferences = new UserPreferencesService(_gate);
        var navigation = Substitute.For<IAppNavigationService>();
        _shown = null;
        navigation.ShowStartWorkoutSheetAsync(Arg.Do<StartWorkoutSheetViewModel>(vm => _shown = vm), Arg.Any<PopupCloser>()).Returns(Task.CompletedTask);
        var launcher = new WorkoutLaunchService(navigation, _preferences, Substitute.For<IAppLogger>());
        var catalog = new WorkoutCatalogService(_preferences, new WorkoutPlanningService(new WorkoutPlanner(), new WorkoutValidator()), AdaptationFixtures.Service());
        var curated = new CuratedCatalogService(new FakeCatalogSource { Online = false }, new InMemoryCuratedCache());
        _sheet = new StartWorkoutSheetService(navigation, launcher, _preferences, new WorkoutTexts(), Substitute.For<IAppLogger>(), curated, catalog);
    }

    [TearDown]
    public void TearDown() => AppResources.Culture = null;

    private void Train(params CombatSport[] sports) => _store.Stored = new UserPreferences(sports, TrainingMode.HeavyBag);

    private CatalogViewModel Templates(InMemoryFavoriteWorkoutsPort? favoriteStore = null, InMemoryCuratedCache? curatedCache = null)
    {
        var catalog = new WorkoutCatalogService(_preferences, new WorkoutPlanningService(new WorkoutPlanner(), new WorkoutValidator()), AdaptationFixtures.Service());
        var curated = new CuratedBrowseService(new CuratedCatalogService(new FakeCatalogSource { Online = false }, curatedCache ?? new InMemoryCuratedCache()), _preferences);
        var favorites = TestFavoriteWorkouts.Service(favoriteStore ?? new InMemoryFavoriteWorkoutsPort(), new MutableClock(DateTimeOffset.UnixEpoch));
        return new CatalogViewModel(catalog, curated, favorites, new WorkoutTexts(), _sheet, Substitute.For<IAppLogger>());
    }

    [Test]
    public async Task Workouts_OneTrainingSport_CanBrowseAllSportsButOnlyGenerateForEnabledSport()
    {
        Train(CombatSport.Boxing);
        var cache = CuratedCatalogFixtures.KickboxingCatalog();
        var screen = Templates(curatedCache: cache);

        await screen.LoadCommand.ExecuteAsync(null);
        var kickboxing = screen.SportOptions.Single(option => option.Sport == CombatSport.Kickboxing);
        kickboxing.IsSelected = true;
        await screen.SelectSportCommand.ExecuteAsync(kickboxing);

        Assert.That(screen.HasSportChoice, Is.True);
        Assert.That(screen.SportOptions.Select(option => option.Sport), Is.EquivalentTo(Enum.GetValues<CombatSport>()));
        Assert.That(screen.Sections.Select(section => section.Objective), Is.EqualTo(WorkoutFocusCatalog.All));
        Assert.That(screen.Sections.All(section => !section.CanGenerate), Is.True);
        Assert.That(screen.NeedsTrainingSettingsToGenerate, Is.True);
        Assert.That(screen.Sections.SelectMany(section => section.Workouts).Select(row => row.Plan.Id), Does.Contain("kickboxing-authored"));
        Assert.That(_store.Stored!.Sports, Is.EqualTo(new[] { CombatSport.Boxing }));

        await screen.GenerateCommand.ExecuteAsync(screen.Sections.First());

        Assert.That(_shown, Is.Null);
    }

    [Test]
    public async Task Workouts_CuratedCacheReadFails_GenerationRemainsAvailable()
    {
        Train(CombatSport.Boxing);
        var cache = new InMemoryCuratedCache { ReadFailure = new IOException("cache unavailable") };
        var screen = Templates(curatedCache: cache);

        await screen.LoadCommand.ExecuteAsync(null);

        Assert.That(screen.HasFailed, Is.True);
        Assert.That(screen.Sections.Select(section => section.Objective), Is.EqualTo(WorkoutFocusCatalog.All));
    }

    [Test]
    public async Task Workouts_FavoriteReadFails_GenerationRemainsAvailable()
    {
        Train(CombatSport.Boxing);
        var favorites = new InMemoryFavoriteWorkoutsPort { ReadFailure = new UserDataStoreException(UserDataStoreError.Unavailable, "favorites unavailable") };
        var screen = Templates(favoriteStore: favorites);

        await screen.LoadCommand.ExecuteAsync(null);

        Assert.That(screen.HasFailed, Is.True);
        Assert.That(screen.Sections.Select(section => section.Objective), Is.EqualTo(WorkoutFocusCatalog.All));
    }

    [Test]
    public async Task Templates_PickingASportSavesItAndTheNextVisitShowsIt()
    {
        Train(CombatSport.Boxing, CombatSport.MuayThai);
        var screen = Templates();
        await screen.LoadCommand.ExecuteAsync(null);
        var muayThai = screen.SportOptions.Single(o => o.Sport == CombatSport.MuayThai);

        muayThai.IsSelected = true;
        await screen.SelectSportCommand.ExecuteAsync(muayThai);
        var reopened = Templates();
        await reopened.LoadCommand.ExecuteAsync(null);

        Assert.That(screen.HasSportChoice, Is.True);
        Assert.That(screen.SportOptions.Where(o => o.IsSelected).Select(o => o.Name), Is.EqualTo(new[] { "Muay Thai" }));
        Assert.That(_store.Stored!.TemplateSport, Is.EqualTo(CombatSport.MuayThai));
        Assert.That(reopened.SportOptions.Single(o => o.IsSelected).Sport, Is.EqualTo(CombatSport.MuayThai));
    }

    [Test]
    public async Task Templates_APickThatCannotBeSaved_KeepsThePreviousSportAndSaysSo()
    {
        Train(CombatSport.Boxing, CombatSport.MuayThai);
        var screen = Templates();
        await screen.LoadCommand.ExecuteAsync(null);
        var muayThai = screen.SportOptions.Single(o => o.Sport == CombatSport.MuayThai);
        _store.Failure = new UserDataStoreException(UserDataStoreError.Unavailable, "down");

        muayThai.IsSelected = true;
        await screen.SelectSportCommand.ExecuteAsync(muayThai);

        Assert.That(screen.HasSaveFailed, Is.True);
        Assert.That(screen.SportOptions.Single(o => o.IsSelected).Sport, Is.EqualTo(CombatSport.Boxing));
    }

    [Test]
    public async Task Workouts_GeneratedWhileThePickIsBeingSaved_UsesThePickedSport()
    {
        Train(CombatSport.Boxing, CombatSport.MuayThai);
        var screen = Templates();
        await screen.LoadCommand.ExecuteAsync(null);
        var save = _gate.HoldNextSave();

        var picking = screen.SelectSportCommand.ExecuteAsync(screen.SportOptions.Single(o => o.Sport == CombatSport.MuayThai));
        var opening = screen.GenerateCommand.ExecuteAsync(screen.Sections.First());
        var openedEarly = _shown is not null;
        save.SetResult();
        await Task.WhenAll(picking, opening);

        Assert.That(openedEarly, Is.False);
        Assert.That(_shown!.Subtitle, Does.StartWith("Muay Thai · "));
    }

    [Test]
    public async Task Templates_PickingBackWhileTheFirstPickIsBeingSaved_KeepsTheLatestPick()
    {
        Train(CombatSport.Boxing, CombatSport.MuayThai);
        var screen = Templates();
        await screen.LoadCommand.ExecuteAsync(null);
        var save = _gate.HoldNextSave();

        var first = screen.SelectSportCommand.ExecuteAsync(screen.SportOptions.Single(o => o.Sport == CombatSport.MuayThai));
        var second = screen.SelectSportCommand.ExecuteAsync(screen.SportOptions.Single(o => o.Sport == CombatSport.Boxing));
        save.SetResult();
        await Task.WhenAll(first, second);

        Assert.That(_store.Stored!.TemplateSport, Is.EqualTo(CombatSport.Boxing));
        Assert.That(screen.SportOptions.Single(option => option.IsSelected).Sport, Is.EqualTo(CombatSport.Boxing));
        Assert.That(screen.Sections.Select(section => section.Objective), Is.EqualTo(WorkoutFocusCatalog.All));
    }

    [Test]
    public async Task Workouts_FavoriteSaveFails_ShowsTheFavoriteError()
    {
        Train(CombatSport.Boxing);
        var favorites = new InMemoryFavoriteWorkoutsPort
        {
            SaveFailure = new UserDataStoreException(UserDataStoreError.Unavailable, "favorites unavailable"),
        };
        var screen = Templates(favoriteStore: favorites);
        var row = new WorkoutRow("Technique", "Boxing", Workout(), null);

        await screen.ToggleFavoriteCommand.ExecuteAsync(row);

        Assert.That(screen.HasFavoriteFailed, Is.True);
        Assert.That(row.IsFavorite, Is.False);
    }

    [Test]
    public void WorkoutRow_FavoriteAccessibilityNameTracksItsSavedState()
    {
        var row = new WorkoutRow("Technique", "Boxing", Workout(), null);

        Assert.That(row.FavoriteAccessibilityName, Is.EqualTo(AppResources.FavoriteAddButton));
        row.FavoriteId = "saved-id";

        Assert.That(row.FavoriteAccessibilityName, Is.EqualTo(AppResources.FavoriteRemoveButton));
    }

    [Test]
    public async Task Templates_APickMadeWhileTheScreenReloads_IsNotOverwritten()
    {
        Train(CombatSport.Boxing, CombatSport.MuayThai);
        var screen = Templates();
        await screen.LoadCommand.ExecuteAsync(null);
        var read = _gate.HoldNextLoad();

        var reloading = screen.LoadCommand.ExecuteAsync(null);
        await screen.SelectSportCommand.ExecuteAsync(screen.SportOptions.Single(o => o.Sport == CombatSport.MuayThai));
        read.SetResult();
        await reloading;

        Assert.That(screen.SportOptions.Single(o => o.IsSelected).Sport, Is.EqualTo(CombatSport.MuayThai));
        Assert.That(_store.Stored!.TemplateSport, Is.EqualTo(CombatSport.MuayThai));
    }

    [Test]
    public void Cards_NameTheSport()
    {
        var plan = Workout();
        var texts = new WorkoutTexts();

        Assert.That(texts.CreateProposalCard(plan, 0).Summary, Is.EqualTo(texts.SportSummary(plan)));
    }

    [Test]
    public void WorkoutRows_UseAuthoredNamesAndFallBackToTheFocusName()
    {
        var texts = new WorkoutTexts();
        var plans = new[]
        {
            NamedWorkout("boxing-bag-combination-progressions", CombatSport.Boxing),
            NamedWorkout("kickboxing-bag-transition-progressions", CombatSport.Kickboxing),
            NamedWorkout("muay-thai-bag-strike-transitions", CombatSport.MuayThai),
            NamedWorkout("generated-technique", CombatSport.Boxing),
        };

        var rows = texts.CreateRows(plans, []);

        Assert.That(rows.Select(row => row.Title), Is.EqualTo(new[]
        {
            "Boxing Combo Progressions",
            "Kickboxing Transitions",
            "Muay Thai Strike Transitions",
            "Technique",
        }));
    }

    private static WorkoutPlan NamedWorkout(string id, CombatSport sport) =>
        new(id, sport, "standard", WorkoutObjective.Technique, SkillLevel.Advanced, TrainingMode.HeavyBag, 4, [Round("r1")]);

    [Test]
    public void Popup_SummaryWithTheSport_StillFollowsTheWarmUpSwitch()
    {
        var plan = Workout(warmUp: Round("w", 120, 30));
        var texts = new WorkoutTexts();
        var navigation = Substitute.For<IAppNavigationService>();
        var popup = new StartWorkoutSheetViewModel(
            "Power", texts.SportSummary(plan), plan, UserPreferences.Default,
            new WorkoutLaunchService(navigation, _preferences, Substitute.For<IAppLogger>()),
            navigation, _preferences, texts, new PopupCloser(), Substitute.For<IAppLogger>());
        var withWarmUp = popup.Subtitle;

        popup.IncludeWarmUp = false;

        Assert.That(withWarmUp, Is.EqualTo(texts.SportSummary(plan)));
        Assert.That(popup.Subtitle, Is.Not.EqualTo(withWarmUp).And.StartWith(texts.SportName(plan.Sport)));
    }
}
