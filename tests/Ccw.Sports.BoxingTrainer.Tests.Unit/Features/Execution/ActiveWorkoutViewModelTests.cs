using System.Globalization;
using Ccw.Sports.BoxingTrainer.Domain.Execution;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Maui;
using Ccw.Sports.BoxingTrainer.CompositionRoot;
using Ccw.Sports.BoxingTrainer.Maui.Features.ActiveWorkout.ViewModels;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Navigation;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Execution;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Workouts;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Support;
using Ccw.Foundation.Logging.Abstractions;
using Ccw.Foundation.Ads;
using Ccw.Foundation.UserPromptCoordination;
using Ccw.Sports.BoxingTrainer.Application.Features.Execution.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Execution.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.History.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services;
using NSubstitute;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Execution;

/// <summary>Shared virtual-clock wiring for active-workout screen tests; it connects the view model to the execution engine, navigation and prompt fakes.</summary>
public abstract class ActiveWorkoutViewModelTestBase
{
    private protected const string ManualOnlyCategory = "ManualOnly";
    private protected static readonly TimeSpan Limit = TimeSpan.FromMinutes(5);
    private protected ExecutionTestRig _rig = null!;
    private protected WorkoutLaunchService _launcher = null!;
    private protected IAppNavigationService _navigation = null!;
    private protected IAlertDisplay _alerts = null!;
    private protected ActiveWorkoutViewModel _sut = null!;

    [SetUp]
    public void SetUp()
    {
        AppResources.Culture = CultureInfo.InvariantCulture;
        _rig = new ExecutionTestRig();
        _navigation = Substitute.For<IAppNavigationService>();
        _launcher = new WorkoutLaunchService(_navigation, new Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services.UserPreferencesService(new Ccw.Sports.BoxingTrainer.Tests.Unit.Features.UserData.InMemoryUserPreferencesPort()), Substitute.For<IAppLogger>());
        _alerts = Substitute.For<IAlertDisplay>();
        _sut = CreateViewModel();
    }

    [TearDown]
    public void TearDown() => AppResources.Culture = null;

    private protected static readonly WorkoutPlan Plan = TwoRoundPlan();

    private protected static WorkoutPlan TwoRoundPlan() => WorkoutPlanFixtures.Workout([
        WorkoutPlanFixtures.Round("r1", 20, 0, WorkoutPlanFixtures.Drill("d1", DrillExecutionMode.Conditioning, 10), WorkoutPlanFixtures.Drill("d2", DrillExecutionMode.Conditioning, 10)),
        WorkoutPlanFixtures.Round("r2", 10, 0, WorkoutPlanFixtures.Drill("d3", DrillExecutionMode.Conditioning, 10)),
    ]);

    private protected static WorkoutPlan DifferentPlan() => new("w2", CombatSport.Boxing, "boxing-standard", WorkoutObjective.Technique, SkillLevel.Beginner,
        TrainingMode.Shadowboxing, 4, [WorkoutPlanFixtures.Round("other", 10, 0, WorkoutPlanFixtures.Drill("other-d", DrillExecutionMode.Conditioning, 10))]);

    private protected async Task<Task> StartAsync()
    {
        _launcher.Prepare(Plan);
        var load = _sut.LoadCommand.ExecuteAsync(null);
        await _rig.Pump(TimeSpan.FromSeconds(3));
        return load;
    }

    private protected ActiveWorkoutViewModel CreateViewModel(IAdRegistry? adRegistry = null, CallPauseService? callPause = null,
        CommandSpacingService? commandSpacing = null, VoiceSpeedService? voiceSpeed = null)
    {
        var coordinator = new ActiveWorkoutCoordinator(_rig.Engine, _rig.Control, _rig.Recovery, new WorkoutCueStyleService(_rig.Registry), _rig.SettingsRefresh);
        return new ActiveWorkoutViewModel(coordinator, new WorkoutHistoryService(_rig.History), _launcher, new ActiveWorkoutTexts(), new WorkoutTexts(), _navigation, _alerts, Substitute.For<IAppLogger>(), _rig.Clock, adRegistry: adRegistry, callPause: callPause, commandSpacing: commandSpacing, voiceSpeed: voiceSpeed);
    }

    private protected Task<int> Finish(Task load) => _rig.PumpUntilDone(Task.Run(async () => { await load; return 0; }), Limit);

    private protected async Task LeaveACheckpointAsync(WorkoutPlan? plan = null)
    {
        using var cts = new CancellationTokenSource();
        var first = _rig.Engine.Handle(new StartWorkoutCommand(plan ?? Plan), cts.Token);
        await _rig.Pump(TimeSpan.FromSeconds(3));
        await cts.CancelAsync();
        await _rig.PumpUntilDone(first, Limit);
        Assert.That(await _rig.Recovery.Handle(new Ccw.Sports.BoxingTrainer.Application.Features.Execution.Queries.GetPendingCheckpointQuery()), Is.Not.Null);
    }


}

/// <summary>Tests the active-workout view model's display behavior through the shared virtual-clock harness.</summary>
[TestFixture]
public sealed class ActiveWorkoutViewModelDisplayTests : ActiveWorkoutViewModelTestBase
{
    [Test]
    public async Task DuringRest_UsesDedicatedScreenAndReturnsToWorkoutAfterTheInterval()
    {
        var plan = WorkoutPlanFixtures.Workout([
            WorkoutPlanFixtures.Round("rest-screen", 10, 10, WorkoutPlanFixtures.Drill("drill", DrillExecutionMode.Conditioning, 10)),
            WorkoutPlanFixtures.Round("next-round", 10, 0, WorkoutPlanFixtures.Drill("next-drill", DrillExecutionMode.Conditioning, 10)),
        ]);
        _launcher.Prepare(plan);
        var load = _sut.LoadCommand.ExecuteAsync(null);
        await _rig.Pump(TimeSpan.FromSeconds(14));

        Assert.That((_sut.ShowRestScreen, _sut.ShowWorkoutScreen, _sut.CanSkip, _sut.PauseResumeText),
            Is.EqualTo((true, false, true, AppResources.ActiveWorkoutPauseButton)));
        Assert.That(_sut.ClockText, Is.Not.Empty);
        await _rig.Pump(TimeSpan.FromSeconds(10));
        Assert.That(_sut.ShowRestScreen, Is.False);
        Assert.That(_sut.ShowWorkoutScreen, Is.True);
        await Finish(load);
    }

    [Test]
    public async Task ACheckpointOfAnOldStyleWorkout_IsDiscardedWithoutAsking()
    {
        var old = WorkoutPlanFixtures.Workout([WorkoutPlanFixtures.Round("r1", 20, 0, WorkoutPlanFixtures.Drill("d1", DrillExecutionMode.IndividualCommands, 20))]);
        await LeaveACheckpointAsync(old);
        _alerts.ConfirmAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>()).Returns(true);

        _launcher.Prepare(old);
        var load = _sut.LoadCommand.ExecuteAsync(null);
        await _rig.Pump(TimeSpan.FromSeconds(1));

        await _alerts.DidNotReceive().ConfirmAsync("Continue workout?", Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>());
        Assert.That(_sut.Headline, Is.Not.EqualTo("Paused"));
        await Finish(load);
    }
    [Test]
    public async Task TheCueStyleButton_SwitchesWhatTheCoachAndTheScreenCall()
    {
        var plan = WorkoutPlanFixtures.Workout([WorkoutPlanFixtures.Round("r1", 20, 0, WorkoutPlanFixtures.Drill("d1", DrillExecutionMode.TimedSelfPacedRepetition, 20))]);
        _launcher.Prepare(plan);
        var load = _sut.LoadCommand.ExecuteAsync(null);
        await _rig.Pump(TimeSpan.FromSeconds(8));
        var named = (_sut.CanSwitchCueStyle, _sut.CueStyleText, Combo: _sut.ComboParts.Select(p => p.Text).First());

        _sut.ToggleCueStyleCommand.Execute(null);
        var numbered = (_sut.CueStyleText, Combo: _sut.ComboParts.Select(p => p.Text).First());
        _sut.ToggleCueStyleCommand.Execute(null);

        Assert.That(named, Is.EqualTo((true, "Punch names", "Jab")));
        Assert.That(numbered, Is.EqualTo(("Numeric system", "1")));
        Assert.That(_sut.CueStyleText, Is.EqualTo("Punch names"));
        await Finish(load);
        Assert.That(_sut.CanSwitchCueStyle, Is.False);
    }
    [Test]
    public async Task TheCueStyleButton_LeavesWithTheOtherControlsWhenTheWorkoutFails()
    {
        var load = await StartAsync();
        var running = _sut.CanSwitchCueStyle;
        var changed = new List<string?>();
        _sut.PropertyChanged += (_, args) => changed.Add(args.PropertyName);

        _sut.HasFailed = true;

        Assert.That((running, _sut.CanSwitchCueStyle), Is.EqualTo((true, false)));
        Assert.That(changed, Does.Contain(nameof(ActiveWorkoutViewModel.CanSwitchCueStyle)));
        _sut.HasFailed = false;
        await Finish(load);
    }
    [Test]
    public async Task FailedInitialSnapshotWrite_StopsRefreshLoopBeforeANewerRun()
    {
        _rig.History.Failing = true;
        _launcher.Prepare(Plan);
        await _sut.LoadCommand.ExecuteAsync(null);
        Assert.That(_sut.HasFailed, Is.True);
        Assert.That(_rig.Clock.ScheduledTimerCount, Is.Zero);
        _rig.Clock.Advance(TimeSpan.FromSeconds(1));
        Assert.That(_rig.Clock.ScheduledTimerCount, Is.Zero);
    }
    [Test]
    public async Task WithoutAPendingWorkout_ShowsTheNoWorkoutMessage()
    {
        await _sut.LoadCommand.ExecuteAsync(null);
        Assert.That(_sut.Headline, Is.EqualTo(AppResources.ActiveWorkoutNoWorkout));
        Assert.That(_sut.IsFinished, Is.False);
    }
    [Test]
    public async Task WhileTraining_ShowsRoundDrillCountdownComboAndPace()
    {
        var load = await StartAsync();

        Assert.That(_sut.Headline, Is.EqualTo("Round 1 of 2"));
        Assert.That(_sut.Detail, Is.EqualTo("Drill 1 of 2"));
        Assert.That(_sut.ClockText, Is.EqualTo("0:17").Or.EqualTo("0:18"), "round time left, counted down");
        Assert.That(_sut.ComboParts.Select(p => p.Text), Is.EqualTo(new[] { "Jab", "Cross" }));
        Assert.That(_sut.ComboSize, Is.EqualTo(ComboTextSize.Large));
        Assert.That(_sut.PaceText, Is.EqualTo("Tempo 1.0×"));
        Assert.That(_sut.PaceTone, Is.EqualTo(PaceTone.Nominal));
        Assert.That(_sut.CanAdjustPace && _sut.CanSkip, Is.True);
        await _rig.PumpUntilDone(Task.Run(async () => { await load; return 0; }), Limit);
    }

    [Test]
    public async Task WhileTraining_DisplaysTempoFromTheEffectiveFineTunedTimings()
    {
        var settings = new InMemorySettings();
        var callPause = new CallPauseService(settings);
        callPause.Handle(new SaveCallPauseBaseCommand(1500));
        callPause.Handle(new SaveCallPausePerStrikeCommand(500));
        var commandSpacing = new CommandSpacingService(settings);
        commandSpacing.Handle(new SaveCommandSpacingCommand(0));
        var voiceSpeed = new VoiceSpeedService(settings);
        voiceSpeed.Handle(new SaveVoiceSpeedCommand(125));
        _sut = CreateViewModel(callPause: callPause, commandSpacing: commandSpacing, voiceSpeed: voiceSpeed);

        var load = await StartAsync();
        var expectedTempo = PureWorkoutTempo.CalculatePercent(100, 1500, 500, 0, 125);

        Assert.That(_sut.PaceText, Is.EqualTo(new ActiveWorkoutTexts().Pace(expectedTempo)));
        await _rig.PumpUntilDone(Task.Run(async () => { await load; return 0; }), Limit);
    }

    [Test]
    public async Task RestInterval_UsesDedicatedPresentationAndReturnsToWorkoutWhenItEnds()
    {
        var plan = WorkoutPlanFixtures.Workout([
            WorkoutPlanFixtures.Round("r1", 8, 5, WorkoutPlanFixtures.Drill("d1", DrillExecutionMode.Conditioning, 8)),
            WorkoutPlanFixtures.Round("r2", 8, 0, WorkoutPlanFixtures.Drill("d2", DrillExecutionMode.Conditioning, 8)),
        ]);
        _launcher.Prepare(plan);
        var load = _sut.LoadCommand.ExecuteAsync(null);

        for (var i = 0; i < 20 && !_sut.IsResting; i++)
        {
            await _rig.Pump(TimeSpan.FromSeconds(1));
        }

        Assert.That(_sut.ShowRestScreen, Is.True);
        Assert.That(_sut.ShowWorkoutScreen, Is.False);
        Assert.That(_sut.ClockText, Is.Not.Empty);

        for (var i = 0; i < 10 && _sut.IsResting; i++)
        {
            await _rig.Pump(TimeSpan.FromSeconds(1));
        }

        Assert.That(_sut.IsResting, Is.False);
        Assert.That(_sut.ShowRestScreen, Is.False);
        Assert.That(_sut.ShowWorkoutScreen, Is.True);
        await Finish(load);
    }
    [Category(ManualOnlyCategory)]
    [Test]
    public async Task DuringTheWarmUp_TheSkipButtonNamesItAndTheRingKeepsItsSize()
    {
        _launcher.Prepare(WorkoutPlanFixtures.Workout(
            [WorkoutPlanFixtures.Round("r1", 20, 0, WorkoutPlanFixtures.Drill("d1", DrillExecutionMode.Conditioning, 10))],
            warmUp: WorkoutPlanFixtures.Round("w", 20, 0, WorkoutPlanFixtures.Drill("w-d", DrillExecutionMode.Conditioning, 10))));

        var load = _sut.LoadCommand.ExecuteAsync(null);
        await _rig.Pump(TimeSpan.FromSeconds(3));

        Assert.That((_sut.SkipText, _sut.HasLongCombos, _sut.UsesCompactRing), Is.EqualTo((AppResources.ActiveWorkoutSkipWarmUpButton, false, false)));
        await Finish(load);
    }
    [Test]
    public async Task WhileACombinationIsCalled_TheMoveBeingSaidIsMarked()
    {
        _alerts.ConfirmAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>()).Returns(true);
        _launcher.Prepare(WorkoutPlanFixtures.CalledWorkout());
        var load = _sut.LoadCommand.ExecuteAsync(null);
        while (!_rig.Plays("cross").Any())
        {
            await _rig.Pump(TimeSpan.FromMilliseconds(100));
        }

        Assert.That(_sut.ComboParts.Select(p => p.State), Is.EqualTo(new[] { ComboPartState.Spoken, ComboPartState.Current }));
        await _rig.Pump(TimeSpan.FromSeconds(1));
        Assert.That(_sut.ComboParts.Select(p => p.State), Has.All.EqualTo(ComboPartState.Idle));
        await _sut.EndCommand.ExecuteAsync(null);
        await Finish(load);
    }
}


/// <summary>Tests the active-workout view model's control behavior through the shared virtual-clock harness.</summary>
[TestFixture]
public sealed class ActiveWorkoutViewModelControlTests : ActiveWorkoutViewModelTestBase
{
    [Test]
    public async Task WorkoutCompletion_ShowsPreparedInterstitialBeforeExposingSummary()
    {
        var ads = Substitute.For<IAdRegistry>();
        ads.PrepareAsync(AdSlots.WorkoutComplete, Arg.Any<CancellationToken>()).Returns(Task.FromResult(true));
        var summaryWasVisibleWhenAdShown = true;
        ads.ShowAsync(AdSlots.WorkoutComplete, AdRequestOrigin.Unsolicited, Arg.Any<CancellationToken>())
            .Returns(_ =>
            {
                summaryWasVisibleWhenAdShown = _sut.Summary is not null || _sut.IsFinished;
                return Task.FromResult<AdRequestResult>(null!);
            });
        _sut = CreateViewModel(ads);
        var load = await StartAsync();

        await Finish(load);

        await ads.Received(1).ShowAsync(AdSlots.WorkoutComplete, AdRequestOrigin.Unsolicited, Arg.Any<CancellationToken>());
        Assert.That(summaryWasVisibleWhenAdShown, Is.False);
        Assert.That(_sut.Summary!.FinalState, Is.EqualTo(WorkoutExecutionState.Completed));
    }

    [Test]
    public async Task UserEndedWorkout_DoesNotShowWorkoutCompletionInterstitial()
    {
        var ads = Substitute.For<IAdRegistry>();
        ads.PrepareAsync(AdSlots.WorkoutComplete, Arg.Any<CancellationToken>()).Returns(Task.FromResult(true));
        _sut = CreateViewModel(ads);
        _alerts.ConfirmAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>()).Returns(true);
        var load = await StartAsync();

        await _sut.EndCommand.ExecuteAsync(null);
        await Finish(load);

        Assert.That(_sut.Summary!.FinalState, Is.EqualTo(WorkoutExecutionState.Interrupted));
        await ads.DidNotReceive().ShowAsync(AdSlots.WorkoutComplete, AdRequestOrigin.Unsolicited, Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task WorkoutCompletion_WhenInterstitialIsNotPreparedStillShowsSummary()
    {
        var ads = Substitute.For<IAdRegistry>();
        ads.PrepareAsync(AdSlots.WorkoutComplete, Arg.Any<CancellationToken>()).Returns(Task.FromResult(false));
        _sut = CreateViewModel(ads);
        var load = await StartAsync();

        await Finish(load);

        Assert.That(_sut.IsFinished, Is.True);
        Assert.That(_sut.Summary!.FinalState, Is.EqualTo(WorkoutExecutionState.Completed));
        await ads.DidNotReceive().ShowAsync(AdSlots.WorkoutComplete, AdRequestOrigin.Unsolicited, Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task WorkoutCompletion_WhenInterstitialPreparationThrowsStillShowsSummary()
    {
        var ads = Substitute.For<IAdRegistry>();
        ads.PrepareAsync(AdSlots.WorkoutComplete, Arg.Any<CancellationToken>())
            .Returns<Task<bool>>(_ => throw new InvalidOperationException("Ad unavailable"));
        _sut = CreateViewModel(ads);
        var load = await StartAsync();

        await Finish(load);

        Assert.That(_sut.IsFinished, Is.True);
        Assert.That(_sut.Summary!.FinalState, Is.EqualTo(WorkoutExecutionState.Completed));
        await ads.DidNotReceive().ShowAsync(AdSlots.WorkoutComplete, AdRequestOrigin.Unsolicited, Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task WorkoutCompletion_WhenShowingInterstitialThrowsStillShowsSummary()
    {
        var ads = Substitute.For<IAdRegistry>();
        ads.PrepareAsync(AdSlots.WorkoutComplete, Arg.Any<CancellationToken>()).Returns(Task.FromResult(true));
        ads.ShowAsync(AdSlots.WorkoutComplete, AdRequestOrigin.Unsolicited, Arg.Any<CancellationToken>())
            .Returns<Task<AdRequestResult>>(_ => throw new InvalidOperationException("Ad unavailable"));
        _sut = CreateViewModel(ads);
        var load = await StartAsync();

        await Finish(load);

        Assert.That(_sut.IsFinished, Is.True);
        Assert.That(_sut.Summary!.FinalState, Is.EqualTo(WorkoutExecutionState.Completed));
    }

    [Test]
    public async Task PauseOrResume_TogglesThePausedState()
    {
        var load = await StartAsync();

        _sut.PauseOrResumeCommand.Execute(null);
        Assert.That(_sut.IsPaused, Is.True);
        Assert.That(_sut.Headline, Is.EqualTo("Paused"));
        Assert.That(_sut.Detail, Is.EqualTo("Round 1 of 2"));
        Assert.That(_sut.CanAdjustPace, Is.False);

        _sut.PauseOrResumeCommand.Execute(null);
        Assert.That(_sut.IsPaused, Is.False);
        Assert.That(_sut.Headline, Is.EqualTo("Round 1 of 2"));
        await _rig.PumpUntilDone(Task.Run(async () => { await load; return 0; }), Limit);
    }
    [Test]
    public async Task TheCogwheel_PausesTheWorkoutAndOpensSettings_AndReturningResumesIt()
    {
        var load = await StartAsync();

        await _sut.OpenSettingsCommand.ExecuteAsync(null);

        Assert.That(_sut.IsPaused, Is.True);
        await _navigation.Received(1).NavigateToTrainingSettingsAsync();

        _sut.ResumeAfterSettingsCommand.Execute(null);

        Assert.That(_sut.IsPaused, Is.False);
        Assert.That(_sut.Headline, Is.EqualTo("Round 1 of 2"));
        await _rig.PumpUntilDone(Task.Run(async () => { await load; return 0; }), Limit);
    }
    [Test]
    public async Task TheCogwheel_LeavesAWorkoutThatWasPausedByTheUserPaused()
    {
        var load = await StartAsync();
        _sut.PauseOrResumeCommand.Execute(null);

        await _sut.OpenSettingsCommand.ExecuteAsync(null);
        _sut.ResumeAfterSettingsCommand.Execute(null);

        Assert.That(_sut.IsPaused, Is.True, "only a pause the cogwheel made is undone");
        _sut.PauseOrResumeCommand.Execute(null);
        await _rig.PumpUntilDone(Task.Run(async () => { await load; return 0; }), Limit);
    }
    [Test]
    public async Task ReturningToTheWorkoutWithoutOpeningSettings_DoesNotResumeAUserPause()
    {
        var load = await StartAsync();
        _sut.PauseOrResumeCommand.Execute(null);

        _sut.ResumeAfterSettingsCommand.Execute(null);

        Assert.That(_sut.IsPaused, Is.True);
        _sut.PauseOrResumeCommand.Execute(null);
        await _rig.PumpUntilDone(Task.Run(async () => { await load; return 0; }), Limit);
    }
    [Test]
    public async Task TheCogwheel_IgnoresASecondTapWhileSettingsAreOpen()
    {
        var load = await StartAsync();

        await _sut.OpenSettingsCommand.ExecuteAsync(null);
        await _sut.OpenSettingsCommand.ExecuteAsync(null);

        await _navigation.Received(1).NavigateToTrainingSettingsAsync();
        _sut.ResumeAfterSettingsCommand.Execute(null);
        await _rig.PumpUntilDone(Task.Run(async () => { await load; return 0; }), Limit);
    }
    [Test]
    public async Task FasterAndSlower_ChangeThePaceShown()
    {
        var load = await StartAsync();

        _sut.FasterCommand.Execute(null);
        Assert.That(_sut.PaceText, Is.EqualTo("Tempo 1.2×"));
        Assert.That(_sut.PaceTone, Is.EqualTo(PaceTone.Faster));
        _sut.SlowerCommand.Execute(null);
        _sut.SlowerCommand.Execute(null);
        Assert.That(_sut.PaceText, Is.EqualTo("Tempo 0.8×"));
        Assert.That(_sut.PaceTone, Is.EqualTo(PaceTone.Slower));
        await _rig.PumpUntilDone(Task.Run(async () => { await load; return 0; }), Limit);
    }
    [Test]
    public async Task Skip_EndsTheRoundThenTheRest()
    {
        _launcher.Prepare(WorkoutPlanFixtures.Workout([
            WorkoutPlanFixtures.Round("r1", 20, 30, WorkoutPlanFixtures.Drill("d1", DrillExecutionMode.Conditioning, 10)),
            WorkoutPlanFixtures.Round("r2", 20, 0, WorkoutPlanFixtures.Drill("d2", DrillExecutionMode.Conditioning, 10)),
        ]));
        var load = _sut.LoadCommand.ExecuteAsync(null);
        await _rig.Pump(TimeSpan.FromSeconds(5));
        Assert.That((_sut.SkipText, _sut.CanSkip), Is.EqualTo((AppResources.ActiveWorkoutSkipRoundButton, true)));

        _sut.SkipCommand.Execute(null);
        await _rig.Pump(TimeSpan.FromMilliseconds(500));
        Assert.That((_sut.SkipText, _sut.CanSkip), Is.EqualTo((AppResources.ActiveWorkoutSkipRestButton, true)));

        _sut.SkipCommand.Execute(null);
        await _rig.Pump(TimeSpan.FromMilliseconds(500));
        Assert.That(_sut.SkipText, Is.EqualTo(AppResources.ActiveWorkoutSkipRoundButton));
        await Finish(load);
    }
    [Test]
    public async Task WhenTheWorkoutEnds_IsFinishedAndTheSummaryIsAvailable()
    {
        var load = await StartAsync();
        await _rig.PumpUntilDone(Task.Run(async () => { await load; return 0; }), Limit);

        Assert.That(_sut.IsFinished, Is.True);
        Assert.That(_sut.CanOpenSettings, Is.True, "settings remain available on the completed workout page");
        Assert.That(_sut.Summary!.FinalState, Is.EqualTo(WorkoutExecutionState.Completed));
        Assert.That(_sut.Summary.HistoryEntryId, Is.Not.Null.And.Not.Empty);
        Assert.That(_sut.Headline, Is.EqualTo("Workout complete"));

        await _sut.OpenSettingsCommand.ExecuteAsync(null);
        await _navigation.Received(1).NavigateToTrainingSettingsAsync();
    }
    [Category(ManualOnlyCategory)]
    [Test]
    public async Task SettingsStayHiddenDuringTheClosingAnnouncement()
    {
        var load = await StartAsync();
        for (var i = 0; i < 600 && !_rig.Plays("workout-complete").Any(play => play.End is null); i++)
        {
            await _rig.Pump(TimeSpan.FromMilliseconds(100));
        }

        Assert.That(_sut.IsFinished, Is.False);
        Assert.That(_sut.CanOpenSettings, Is.False);
        await _sut.OpenSettingsCommand.ExecuteAsync(null);
        await _navigation.DidNotReceive().NavigateToTrainingSettingsAsync();
        await Finish(load);
    }
}


/// <summary>Tests the active-workout view model's recovery behavior through the shared virtual-clock harness.</summary>
[TestFixture]
public sealed class ActiveWorkoutViewModelRecoveryTests : ActiveWorkoutViewModelTestBase
{
    [Test]
    public async Task End_AsksFirst_AndWhenConfirmedEndsTheWorkoutAsInterrupted()
    {
        _alerts.ConfirmAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>()).Returns(true);
        var load = await StartAsync();

        await _sut.EndCommand.ExecuteAsync(null);
        await Finish(load);

        await _alerts.Received(1).ConfirmAsync("End workout?", Arg.Any<string>(), "End workout", "Keep going");
        Assert.That(_sut.IsFinished, Is.True);
        Assert.That(_sut.Summary!.FinalState, Is.EqualTo(WorkoutExecutionState.Interrupted));
        Assert.That(_sut.Headline, Is.EqualTo("Workout ended"));
        Assert.That(_sut.ShowControls, Is.False);
        Assert.That(_sut.CanOpenSettings, Is.True);

        await _sut.OpenSettingsCommand.ExecuteAsync(null);
        await _navigation.Received(1).NavigateToTrainingSettingsAsync();
        _sut.ResumeAfterSettingsCommand.Execute(null);
        await _sut.OpenSettingsCommand.ExecuteAsync(null);
        await _navigation.Received(2).NavigateToTrainingSettingsAsync();
    }
    [Test]
    public async Task End_WhenDeclined_CarriesOnWithTheWorkout()
    {
        _alerts.ConfirmAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>()).Returns(false);
        var load = await StartAsync();

        await _sut.EndCommand.ExecuteAsync(null);

        Assert.That(_sut.IsPaused, Is.False);
        Assert.That(_sut.IsFinished, Is.False);
        Assert.That(_rig.Engine.Snapshot!.StopRequested, Is.False);
        await Finish(load);
        Assert.That(_sut.Summary!.FinalState, Is.EqualTo(WorkoutExecutionState.Completed));
    }
    [Test]
    public async Task AnInterruptedWorkoutOfThisPlan_IsOfferedAndContinuedPaused()
    {
        await LeaveACheckpointAsync();
        _alerts.ConfirmAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>()).Returns(true);

        var load = await StartAsync();

        await _alerts.Received(1).ConfirmAsync("Continue workout?", Arg.Any<string>(), "Continue", "Start over");
        Assert.That(_sut.Headline, Is.EqualTo("Paused"), "a continued workout waits for the user");
        _sut.PauseOrResumeCommand.Execute(null);
        await Finish(load);
        Assert.That(_sut.Summary!.FinalState, Is.EqualTo(WorkoutExecutionState.Completed));
    }
    [Test]
    public async Task AfterProcessRecreation_RecoveryUsesTheExactPlanSnapshotFromStartedHistory()
    {
        await LeaveACheckpointAsync();
        AcceptRecoveryOffer();
        RecreateWorkoutViewModel();
        await ContinueRecoveredWorkoutAsync();
    }

    private void AcceptRecoveryOffer() =>
        _alerts.ConfirmAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>()).Returns(true);

    private void RecreateWorkoutViewModel()
    {
        var coordinator = new ActiveWorkoutCoordinator(_rig.Engine, _rig.Control, _rig.Recovery, new WorkoutCueStyleService(_rig.Registry));
        _sut = new ActiveWorkoutViewModel(coordinator, new WorkoutHistoryService(_rig.History), _launcher, new ActiveWorkoutTexts(), new WorkoutTexts(), _navigation, _alerts, Substitute.For<IAppLogger>(), _rig.Clock);
    }

    private async Task ContinueRecoveredWorkoutAsync()
    {
        var load = _sut.LoadCommand.ExecuteAsync(null);
        await VerifyRecoveryOfferAsync();
        AssertRecoveryPaused();
        _sut.PauseOrResumeCommand.Execute(null);
        await Finish(load);
        AssertRecoveredPlan();
    }

    private Task VerifyRecoveryOfferAsync() =>
        _alerts.Received(1).ConfirmAsync("Continue workout?", Arg.Any<string>(), "Continue", "Start over");

    private void AssertRecoveryPaused() => Assert.That(_sut.Headline, Is.EqualTo("Paused"));

    private void AssertRecoveredPlan() => Assert.That(_sut.Summary!.WorkoutPlanId, Is.EqualTo(Plan.Id));
    [Test]
    public async Task StartingAnotherWorkoutWithAnOlderCheckpointWithoutHistoryLink_DiscardsTheStaleCheckpointAndStartsSelectedPlan()
    {
        await LeaveACheckpointAsync();
        await _rig.RemoveHistoryEntryLinkFromPendingCheckpointAsync();
        var selected = DifferentPlan();
        _launcher.Prepare(selected);

        var load = _sut.LoadCommand.ExecuteAsync(null);
        await _rig.Pump(TimeSpan.FromSeconds(1));

        await _alerts.DidNotReceive().ConfirmAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>());
        Assert.That(_sut.Headline, Is.Not.EqualTo(AppResources.ActiveWorkoutNoWorkout));
        await Finish(load);
        Assert.That(_sut.Summary!.WorkoutPlanId, Is.EqualTo(selected.Id));
        Assert.That(await _rig.Recovery.Handle(new Ccw.Sports.BoxingTrainer.Application.Features.Execution.Queries.GetPendingCheckpointQuery()), Is.Null);
    }
    [Test]
    public async Task RecoveryDialogNamesTheStoredWorkoutWhenItDiffersFromTheSelectedWorkout()
    {
        await LeaveACheckpointAsync();
        _alerts.ConfirmAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>()).Returns(true);
        _launcher.Prepare(DifferentPlan());

        var load = _sut.LoadCommand.ExecuteAsync(null);
        await _rig.Pump(TimeSpan.FromMilliseconds(500));

        await _alerts.Received(1).ConfirmAsync("Continue workout?", Arg.Is<string>(message => message.Contains("2 rounds", StringComparison.Ordinal)), "Continue", "Start over");
        _sut.PauseOrResumeCommand.Execute(null);
        await Finish(load);
        Assert.That(_sut.Summary!.WorkoutPlanId, Is.EqualTo(Plan.Id));
    }
    [Test]
    public async Task DecliningTheOffer_DiscardsTheCheckpointAndStartsOver()
    {
        await LeaveACheckpointAsync();
        _alerts.ConfirmAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>()).Returns(false);

        var load = await StartAsync();

        Assert.That(_sut.Headline, Is.EqualTo("Round 1 of 2"));
        await Finish(load);
    }
    [Test]
    public async Task AfterTheWorkoutEnded_DoneOpensTheSurveyForTheRecordedSession()
    {
        var load = await StartAsync();
        await Finish(load);

        await _sut.CloseCommand.ExecuteAsync(null);

        await _navigation.Received(1).NavigateToSurveyAsync(_sut.Summary!.HistoryEntryId!);
    }
    // The plan lasts 30 seconds, so half of it is reached at the 15th second of the first round.
    [TestCase(5, false)]
    [TestCase(18, true)]
    public async Task AfterTheWorkoutWasEndedEarly_DoneAsksForFeedbackOnlyFromHalfOfThePlan(int seconds, bool asks)
    {
        _alerts.ConfirmAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>()).Returns(true);
        _launcher.Prepare(Plan);
        var load = _sut.LoadCommand.ExecuteAsync(null);
        await _rig.Pump(TimeSpan.FromSeconds(seconds));
        await _sut.EndCommand.ExecuteAsync(null);
        await Finish(load);

        await _sut.CloseCommand.ExecuteAsync(null);

        Assert.That(_sut.Summary!.HistoryEntryId, Is.Not.Null, "the session is recorded either way");
        await _navigation.Received(asks ? 1 : 0).NavigateToSurveyAsync(_sut.Summary.HistoryEntryId!);
        await _navigation.Received(asks ? 0 : 1).NavigateBackAsync();
    }
    [Test]
    public async Task AfterTheWorkoutEnded_EndJustLeavesWithoutAsking()
    {
        var load = await StartAsync();
        await Finish(load);

        await _sut.EndCommand.ExecuteAsync(null);

        await _alerts.DidNotReceiveWithAnyArgs().ConfirmAsync(default!, default!, default!, default!);
    }
}
