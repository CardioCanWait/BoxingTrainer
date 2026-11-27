using System.Globalization;
using Ccw.Foundation.Logging.Abstractions;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services;
using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Maui;
using Ccw.Sports.BoxingTrainer.Maui.Features.TrainingSetup.ViewModels;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.UserData;
using NSubstitute;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.TrainingSetup;

/// <summary>The sport choice of the tour and the settings page: saved at once, never empty, and the screen shows what is stored.</summary>
[TestFixture]
public sealed class SportChoiceViewModelTests
{
    private InMemoryUserPreferencesPort _store = null!;
    private GatedUserPreferencesPort _gate = null!;
    private UserPreferencesService _preferences = null!;
    private SportChoiceViewModel _sut = null!;

    [SetUp]
    public async Task SetUp()
    {
        AppResources.Culture = CultureInfo.GetCultureInfo("en");
        _store = new InMemoryUserPreferencesPort();
        _gate = new GatedUserPreferencesPort(_store);
        _preferences = new UserPreferencesService(_gate);
        _sut = Create();
        await _sut.LoadCommand.ExecuteAsync(null);
    }

    private SportChoiceViewModel Create() => new(_preferences, new WorkoutTexts(), Substitute.For<IAppLogger>());

    [TearDown]
    public void TearDown() => AppResources.Culture = null;

    private Task SetAsync(CombatSport sport, bool selected)
    {
        var option = _sut.Options.Single(o => o.Sport == sport);
        option.IsSelected = selected;
        return _sut.ToggleCommand.ExecuteAsync(option);
    }

    private IEnumerable<CombatSport> Selected => _sut.Options.Where(o => o.IsSelected).Select(o => o.Sport);

    [Test]
    public void FirstStart_OffersEverySportWithBoxingSelected()
    {
        Assert.That(_sut.Options.Select(o => o.Name), Is.EqualTo(new[] { "Boxing", "Kickboxing", "Muay Thai" }));
        Assert.That(Selected, Is.EqualTo(new[] { CombatSport.Boxing }));
        Assert.That(_store.Stored, Is.Null);
    }

    [Test]
    public async Task EveryChange_IsSaved()
    {
        await SetAsync(CombatSport.MuayThai, true);
        await SetAsync(CombatSport.Boxing, false);

        Assert.That(_store.Stored!.Sports, Is.EqualTo(new[] { CombatSport.MuayThai }));
        Assert.That(Selected, Is.EqualTo(new[] { CombatSport.MuayThai }));
    }

    [Test]
    public async Task TheLastSport_CannotBeCleared()
    {
        await SetAsync(CombatSport.Boxing, false);

        Assert.That(Selected, Is.EqualTo(new[] { CombatSport.Boxing }));
        Assert.That(_store.Stored, Is.Null);
    }

    [Test]
    public async Task ChangesMadeWhileSaving_EndWithTheLatestChoice()
    {
        var save = _gate.HoldNextSave();

        var first = SetAsync(CombatSport.Kickboxing, true);
        var second = SetAsync(CombatSport.Boxing, false);
        save.SetResult();
        await Task.WhenAll(first, second);

        Assert.That(_store.Stored!.Sports, Is.EqualTo(new[] { CombatSport.Kickboxing }));
    }

    [Test]
    public async Task AScreenOpenedWhileAnEarlierOneIsStillSaving_ShowsAndKeepsTheLatestChoice()
    {
        var save = _gate.HoldNextSave();
        var earlier = SetAsync(CombatSport.Kickboxing, true);

        var reopened = Create();
        var loading = reopened.LoadCommand.ExecuteAsync(null);
        var shownEarly = reopened.Options.Count;
        save.SetResult();
        await Task.WhenAll(earlier, loading);
        var muayThai = reopened.Options.Single(o => o.Sport == CombatSport.MuayThai);
        muayThai.IsSelected = true;
        await reopened.ToggleCommand.ExecuteAsync(muayThai);

        Assert.That(shownEarly, Is.Zero);
        Assert.That(_store.Stored!.Sports, Is.EqualTo(new[] { CombatSport.Boxing, CombatSport.Kickboxing, CombatSport.MuayThai }));
    }

    [Test]
    public async Task SportsThatCannotBeRead_CanBeLoadedAgain()
    {
        _store.Failure = new UserDataStoreException(UserDataStoreError.Unavailable, "down");
        await _sut.LoadCommand.ExecuteAsync(null);
        var failed = (_sut.HasLoadFailed, _sut.Options.Count, _sut.HasSaveFailed);
        _store.Failure = null;

        await _sut.LoadCommand.ExecuteAsync(null);

        Assert.That(failed, Is.EqualTo((true, 0, false)));
        Assert.That((_sut.HasLoadFailed, _sut.Options.Count), Is.EqualTo((false, 3)));
    }

    [Test]
    public async Task AChangeMadeWhileTheScreenReloads_IsNotOverwritten()
    {
        var read = _gate.HoldNextLoad();

        var reloading = _sut.LoadCommand.ExecuteAsync(null);
        await SetAsync(CombatSport.MuayThai, true);
        read.SetResult();
        await reloading;

        Assert.That(Selected, Is.EqualTo(new[] { CombatSport.Boxing, CombatSport.MuayThai }));
    }

    [Test]
    public async Task AChangeThatCannotBeSaved_ShowsTheStoredChoiceAndSaysSo()
    {
        _store.Failure = new UserDataStoreException(UserDataStoreError.Unavailable, "down");

        await SetAsync(CombatSport.MuayThai, true);

        Assert.That(_sut.HasSaveFailed, Is.True);
        Assert.That(Selected, Is.EqualTo(new[] { CombatSport.Boxing }));
    }
}
