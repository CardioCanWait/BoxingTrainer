using System.Globalization;
using Ccw.Foundation.Logging.Abstractions;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Adaptation;
using Ccw.Sports.BoxingTrainer.Application.Features.Audio.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services;
using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Maui;
using Ccw.Sports.BoxingTrainer.Maui.Features.TrainingSetup.ViewModels;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Navigation;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Onboarding;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;
using Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Execution;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.UserData;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Support;
using NSubstitute;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.TrainingSetup;

/// <summary>The first-start setup tour: its five pages, leaving it, and showing again until it was finished or skipped.</summary>
[TestFixture]
public sealed class OnboardingTests
{
    private InMemorySettings _settings = null!;
    private OnboardingService _service = null!;
    private OnboardingViewModel _sut = null!;

    [SetUp]
    public void SetUp()
    {
        AppResources.Culture = CultureInfo.GetCultureInfo("en");
        _settings = new InMemorySettings();
        _service = new OnboardingService(_settings);
        _sut = CreateTour(_settings, _service);
    }

    /// <summary>A tour view model over in-memory stores, also used to build the tour page in startup tests.</summary>
    internal static OnboardingViewModel CreateTour(InMemorySettings settings, OnboardingService service, IUserPreferencesPort? preferences = null)
    {
        var rig = new ExecutionTestRig();
        var style = new VoiceCueStyleService(settings);
        var coach = new CoachSetupViewModel(
            style, new VoiceSelectionService(settings, Substitute.For<IAudioManifestPort>()), new VoiceSampleService(rig.Audio, style, rig.Registry, new CommandSpacingService(settings)),
            new CommandSpacingViewModel(new CommandSpacingService(settings), Substitute.For<IAppLogger>()),
            new VoiceSpeedViewModel(new VoiceSpeedService(settings), Substitute.For<IAppLogger>()),
            new CallPauseBaseViewModel(new CallPauseService(settings), Substitute.For<IAppLogger>()),
            new CallPausePerStrikeViewModel(new CallPauseService(settings), Substitute.For<IAppLogger>()),
            Substitute.For<IAppNavigationService>(), rig.Engine, AdaptationFixtures.Service(), new ActiveWorkoutTexts(), Substitute.For<IAppLogger>());
        var sports = new SportChoiceViewModel(new UserPreferencesService(preferences ?? new InMemoryUserPreferencesPort()), new WorkoutTexts(), Substitute.For<IAppLogger>());
        var stance = new StanceChoiceViewModel(new FighterStanceService(settings), Substitute.For<IAppLogger>());
        return new OnboardingViewModel(sports, stance, coach, service, Substitute.For<IAppLogger>());
    }

    [TearDown]
    public void TearDown() => AppResources.Culture = null;

    private (bool, bool, bool, bool, bool) Shown => (_sut.IsWelcomePage, _sut.IsSportsPage, _sut.IsStancePage, _sut.IsCoachPage, _sut.IsWorkoutPage);

    [Test]
    public void Next_WalksTheFivePagesAndFinishesOnTheLast()
    {
        var pages = new List<(bool, bool, bool, bool, bool)> { Shown };
        for (var i = 0; i < 4; i++)
        {
            _sut.NextCommand.Execute(null);
            pages.Add(Shown);
        }

        var doneBeforeStart = _service.IsCompleted;
        var startLabel = _sut.NextText;
        _sut.NextCommand.Execute(null);

        Assert.That(pages, Is.EqualTo(new[]
        {
            (true, false, false, false, false), (false, true, false, false, false), (false, false, true, false, false),
            (false, false, false, true, false), (false, false, false, false, true),
        }));
        Assert.That((doneBeforeStart, startLabel), Is.EqualTo((false, "Start training")));
        Assert.That((_service.IsCompleted, _service.Completion.IsCompleted), Is.EqualTo((true, true)));
    }

    [Test]
    public void Back_ReturnsToThePreviousPageAndDoesNothingOnTheFirst()
    {
        _sut.BackCommand.Execute(null);
        var onFirst = (_sut.PageIndex, _sut.CanGoBack);
        _sut.NextCommand.Execute(null);
        _sut.BackCommand.Execute(null);

        Assert.That(onFirst, Is.EqualTo((0, false)));
        Assert.That((_sut.PageIndex, _service.IsCompleted), Is.EqualTo((0, false)));
    }

    [TestCase(0)]
    [TestCase(1)]
    [TestCase(2)]
    [TestCase(3)]
    [TestCase(4)]
    public void Skip_OnAnyPage_CompletesTheTour(int page)
    {
        _sut.PageIndex = page;

        _sut.SkipCommand.Execute(null);

        Assert.That(new OnboardingService(_settings).IsCompleted, Is.True);
    }

    [Test]
    public async Task Skip_WhileASportIsBeingSaved_CompletesOnlyAfterTheSave()
    {
        var store = new InMemoryUserPreferencesPort();
        var gate = new GatedUserPreferencesPort(store);
        var tour = CreateTour(_settings, _service, gate);
        await tour.Sports.LoadCommand.ExecuteAsync(null);
        var save = gate.HoldNextSave();
        var muayThai = tour.Sports.Options.Single(o => o.Sport == CombatSport.MuayThai);
        muayThai.IsSelected = true;
        var saving = tour.Sports.ToggleCommand.ExecuteAsync(muayThai);

        var skipping = tour.SkipCommand.ExecuteAsync(null);
        var doneEarly = _service.IsCompleted;
        save.SetResult();
        await Task.WhenAll(saving, skipping);

        Assert.That((doneEarly, _service.IsCompleted), Is.EqualTo((false, true)));
        Assert.That(store.Stored!.Sports, Does.Contain(CombatSport.MuayThai));
    }

    [Test]
    public async Task Skip_WhenThePendingSaveFails_ShowsTheSportPageAndTheNextSkipLeaves()
    {
        var store = new InMemoryUserPreferencesPort();
        var gate = new GatedUserPreferencesPort(store);
        var tour = CreateTour(_settings, _service, gate);
        await tour.Sports.LoadCommand.ExecuteAsync(null);
        var save = gate.HoldNextSave();
        var muayThai = tour.Sports.Options.Single(o => o.Sport == CombatSport.MuayThai);
        muayThai.IsSelected = true;
        var saving = tour.Sports.ToggleCommand.ExecuteAsync(muayThai);
        tour.PageIndex = 3;

        var skipping = tour.SkipCommand.ExecuteAsync(null);
        store.Failure = new UserDataStoreException(UserDataStoreError.Unavailable, "down");
        save.SetResult();
        await Task.WhenAll(saving, skipping);
        var afterFirst = (tour.PageIndex, tour.Sports.HasSaveFailed, _service.IsCompleted);
        await tour.SkipCommand.ExecuteAsync(null);

        Assert.That(afterFirst, Is.EqualTo((1, true, false)));
        Assert.That(_service.IsCompleted, Is.True);
    }

    [Test]
    public void AnAbandonedTour_ShowsAgain()
    {
        _sut.NextCommand.Execute(null);

        Assert.That(new OnboardingService(_settings).IsCompleted, Is.False);
    }
}
