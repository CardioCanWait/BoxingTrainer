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
    private SportChoiceViewModel _sut = null!;

    [SetUp]
    public async Task SetUp()
    {
        AppResources.Culture = CultureInfo.GetCultureInfo("en");
        _store = new InMemoryUserPreferencesPort();
        _gate = new GatedUserPreferencesPort(_store);
        _sut = new SportChoiceViewModel(new UserPreferencesService(_gate), new WorkoutTexts(), Substitute.For<IAppLogger>());
        await _sut.LoadCommand.ExecuteAsync(null);
    }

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
    public async Task AChangeThatCannotBeSaved_ShowsTheStoredChoiceAndSaysSo()
    {
        _store.Failure = new UserDataStoreException(UserDataStoreError.Unavailable, "down");

        await SetAsync(CombatSport.MuayThai, true);

        Assert.That(_sut.HasSaveFailed, Is.True);
        Assert.That(Selected, Is.EqualTo(new[] { CombatSport.Boxing }));
    }
}
