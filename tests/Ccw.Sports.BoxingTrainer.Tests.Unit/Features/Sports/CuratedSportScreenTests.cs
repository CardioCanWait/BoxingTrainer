using System.Globalization;
using System.Text;
using Ccw.Foundation.Logging.Abstractions;
using Ccw.Sports.BoxingTrainer.Application.Features.CuratedCatalog.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.CuratedCatalog.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services;
using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Maui;
using Ccw.Sports.BoxingTrainer.Maui.Features.Curated.ViewModels;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Navigation;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;
using Ccw.Sports.BoxingTrainer.Primitives.Features.CuratedCatalog;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.CuratedCatalog;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.UserData;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Workouts;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Support;
using NSubstitute;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Sports;

/// <summary>The curated screen: it lists the workouts of the sports the user trains, offers "show all sports" only when there are others, and shows the latest load.</summary>
[TestFixture]
public sealed class CuratedSportScreenTests
{
    private InMemoryUserPreferencesPort _store = null!;
    private GatedUserPreferencesPort _gate = null!;
    private UserPreferencesService _preferences = null!;

    [SetUp]
    public void SetUp()
    {
        AppResources.Culture = CultureInfo.GetCultureInfo("en");
        _store = new InMemoryUserPreferencesPort();
        _gate = new GatedUserPreferencesPort(_store);
        _preferences = new UserPreferencesService(_gate);
    }

    [TearDown]
    public void TearDown() => AppResources.Culture = null;

    private void Train(params CombatSport[] sports) => _store.Stored = new UserPreferences(sports, TrainingMode.HeavyBag);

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
        return new CuratedViewModel(new CuratedBrowseService(curated, _preferences), favorites, new WorkoutTexts(), Sheet(), Substitute.For<IAppLogger>());
    }

    private StartWorkoutSheetService Sheet()
    {
        var navigation = Substitute.For<IAppNavigationService>();
        var launcher = new WorkoutLaunchService(navigation, _preferences, Substitute.For<IAppLogger>());
        return new StartWorkoutSheetService(navigation, launcher, _preferences, new WorkoutTexts(), Substitute.For<IAppLogger>());
    }

    [Test]
    public async Task Curated_ASlowerEarlierLoad_DoesNotReplaceTheLatestOne()
    {
        Train(CombatSport.MuayThai);
        var screen = await CuratedAsync();
        await screen.LoadCommand.ExecuteAsync(null);
        var read = _gate.HoldNextLoad();

        screen.ShowAllSports = true;
        var slow = screen.LoadCommand.ExecutionTask!;
        screen.ShowAllSports = false;
        await screen.LoadCommand.ExecutionTask!;
        read.SetResult();
        await slow;

        Assert.That(screen.Rows, Is.Empty);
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
}
