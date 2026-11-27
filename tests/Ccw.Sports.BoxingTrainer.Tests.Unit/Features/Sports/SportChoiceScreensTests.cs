using System.Globalization;
using System.Text;
using Ccw.Foundation.Logging.Abstractions;
using Ccw.Sports.BoxingTrainer.Application.Features.Catalog.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.CuratedCatalog.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.CuratedCatalog.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Planning.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services;
using Ccw.Sports.BoxingTrainer.Domain.Planning;
using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Domain.Validation;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Maui;
using Ccw.Sports.BoxingTrainer.Maui.Features.Catalog.ViewModels;
using Ccw.Sports.BoxingTrainer.Maui.Features.Curated.ViewModels;
using Ccw.Sports.BoxingTrainer.Maui.Features.StartWorkout.ViewModels;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Navigation;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;
using Ccw.Sports.BoxingTrainer.Primitives.Features.CuratedCatalog;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.CuratedCatalog;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.UserData;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Workouts;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Support;
using NSubstitute;
using NUnit.Framework;
using static Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Workouts.WorkoutPlanFixtures;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Sports;

/// <summary>What the screens show for the sports the user trains: the template sport switch, the curated list with its "show all sports" switch and the summary lines that name the sport.</summary>
[TestFixture]
public sealed class SportChoiceScreensTests
{
    private InMemoryUserPreferencesPort _store = null!;
    private UserPreferencesService _preferences = null!;
    private StartWorkoutSheetService _sheet = null!;

    [SetUp]
    public void SetUp()
    {
        AppResources.Culture = CultureInfo.GetCultureInfo("en");
        _store = new InMemoryUserPreferencesPort();
        _preferences = new UserPreferencesService(_store);
        var navigation = Substitute.For<IAppNavigationService>();
        var launcher = new WorkoutLaunchService(navigation, _preferences, Substitute.For<IAppLogger>());
        _sheet = new StartWorkoutSheetService(navigation, launcher, _preferences, new WorkoutTexts(), Substitute.For<IAppLogger>());
    }

    [TearDown]
    public void TearDown() => AppResources.Culture = null;

    private void Train(params CombatSport[] sports) => _store.Stored = new UserPreferences(sports, TrainingMode.HeavyBag);

    private CatalogViewModel Templates()
    {
        var catalog = new WorkoutCatalogService(_preferences, new WorkoutPlanningService(new WorkoutPlanner(), new WorkoutValidator()), new MutableClock(DateTimeOffset.UnixEpoch));
        return new CatalogViewModel(catalog, new WorkoutTexts(), _sheet, Substitute.For<IAppLogger>());
    }

    /// <summary>The curated screen over a catalog holding the one boxing workout of the fixtures.</summary>
    private async Task<CuratedViewModel> CuratedAsync(bool downloaded = true)
    {
        var source = new FakeCatalogSource { Online = downloaded };
        var curated = new CuratedCatalogService(source, new InMemoryCuratedCache());
        if (downloaded)
        {
            var bytes = CuratedCatalogFixtures.WorkoutBytes();
            var entry = CuratedCatalogFixtures.EntryFor(bytes, "w1", 1, "workouts/w1-v1.json");
            source.Files[entry.Path] = bytes;
            source.Catalog = Encoding.UTF8.GetBytes(PureCuratedCatalogJson.Serialize(new CuratedCatalogManifest(1, [entry])));
            await curated.Handle(new SyncCuratedCatalogCommand());
        }

        var favorites = TestFavoriteWorkouts.Service(new InMemoryFavoriteWorkoutsPort(), new MutableClock(DateTimeOffset.UnixEpoch));
        return new CuratedViewModel(new CuratedBrowseService(curated, _preferences), favorites, new WorkoutTexts(), _sheet, Substitute.For<IAppLogger>());
    }

    [Test]
    public async Task Templates_OneSport_HasNoSwitch()
    {
        Train(CombatSport.MuayThai);
        var screen = Templates();

        await screen.LoadCommand.ExecuteAsync(null);

        Assert.That(screen.HasSportChoice, Is.False);
        Assert.That(screen.Sections.SelectMany(s => s).Count(), Is.EqualTo(6));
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
    public async Task Curated_OtherSportsAreHiddenUntilAskedFor()
    {
        Train(CombatSport.MuayThai);
        var screen = await CuratedAsync();

        await screen.LoadCommand.ExecuteAsync(null);
        var hidden = (Rows: screen.Rows.Count, screen.IsEmpty, screen.HasOtherSports, screen.EmptyText);
        screen.ShowAllSports = true;
        await screen.LoadCommand.ExecutionTask!;

        Assert.That(hidden, Is.EqualTo((0, true, true, "No curated workouts for your sports yet.")));
        Assert.That(screen.Rows.Single().Subtitle, Does.StartWith("Boxing · "));
        Assert.That(screen.IsEmpty, Is.False);
    }

    [Test]
    public async Task Curated_OnlyChosenSports_HasNoSwitch()
    {
        Train(CombatSport.Boxing);
        var screen = await CuratedAsync();

        await screen.LoadCommand.ExecuteAsync(null);

        Assert.That(screen.HasOtherSports, Is.False);
        Assert.That(screen.Rows, Has.Count.EqualTo(1));
    }

    [Test]
    public async Task Curated_NothingDownloaded_AsksToConnect()
    {
        var screen = await CuratedAsync(downloaded: false);

        await screen.LoadCommand.ExecuteAsync(null);

        Assert.That(screen.EmptyText, Is.EqualTo(AppResources.CuratedEmpty));
    }

    [Test]
    public void Cards_NameTheSport()
    {
        var plan = Workout();
        var texts = new WorkoutTexts();

        Assert.That(texts.CreateCard(plan).Subtitle, Is.EqualTo($"{texts.SportName(plan.Sport)} · {texts.Summary(plan)}"));
        Assert.That(texts.CreateGoalCard(WorkoutObjective.Technique, plan).Summary, Is.EqualTo(texts.SportSummary(plan)));
    }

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
