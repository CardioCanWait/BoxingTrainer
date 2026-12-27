using Ccw.Sports.BoxingTrainer.Domain.Execution;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Application.Features.History.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.History.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.History.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Navigation;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Execution;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Workouts;
using Ccw.Foundation.Logging.Abstractions;
using Ccw.Foundation.Ads;
using Ccw.Foundation.UserPromptCoordination;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Ccw.Sports.BoxingTrainer.Maui.Features.ActiveWorkout.ViewModels;

/// <summary>
/// View model of the active workout screen and rest presentation. It starts the plan handed over through <see cref="WorkoutLaunchService"/> on the execution engine (through
/// <see cref="ActiveWorkoutCoordinator"/>), shows what the engine reports (status headline, countdown, current combination, pace) and forwards the large
/// Pause/Resume, Slower, Faster, Skip and names-or-numbers buttons and the settings cogwheel (which pauses the workout while the training settings are open and resumes it, with the changed settings applied, when the workout screen returns, and remains available on a finished summary page). During warm-up it exposes the saved explanation preference for the current run. On leaving it opens the feedback survey for a workout that was really taken. The countdown is read live from the engine several times a second, and also whenever the engine reports a
/// change, so state changes appear at once. Values are always assigned on the thread that created the view model (the UI thread in the app).
/// </summary>
public partial class ActiveWorkoutViewModel : ObservableObject
{
    private const string LogCategory = "ActiveWorkout";
    private static readonly TimeSpan RefreshInterval = TimeSpan.FromMilliseconds(250);

    private readonly ActiveWorkoutCoordinator _workout;
    private readonly WorkoutHistoryService _history;
    private readonly WorkoutLaunchService _launcher;
    private readonly ActiveWorkoutTexts _texts;
    private readonly WorkoutTexts _workoutTexts;
    private readonly IAppLogger _logger;
    private readonly TimeProvider _time;
    private readonly IAppNavigationService _navigation;
    private readonly IAlertDisplay _alerts;
    private readonly WarmUpExplanationService? _warmUpExplanation;
    private readonly IAdRegistry? _adRegistry;
    private readonly PerformanceTimeService? _performanceTime;
    private readonly CommandSpacingService? _commandSpacing;
    private readonly VoiceSpeedService? _voiceSpeed;
    private readonly SynchronizationContext? _ui = SynchronizationContext.Current;
    private WorkoutPlan? _plan;
    private IReadOnlyList<WorkoutBlock> _blocks = [];
    private bool _started;
    private bool _ending;
    private bool _settingsOpen;
    private bool _pausedForSettings;
    private bool _syncingWarmUpExplanation;
    private bool _savedWarmUpExplanation;
    private int _performanceTimeMultiplierPercent = PerformanceTimeMultiplier.DefaultPercent;
    private int _commandSpacingMilliseconds = PureCommandSpacing.DefaultMilliseconds;
    private int _voiceSpeedPercent = PureVoiceSpeed.DefaultPercent;
    private Task<bool>? _completionInterstitialPreparation;

    [ObservableProperty]
    private bool warmUpExplanationEnabled = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowWarmUpExplanation))]
    private bool isWarmUp;

    [ObservableProperty]
    private string workoutTitle = string.Empty;

    [ObservableProperty]
    private string headline = string.Empty;

    [ObservableProperty]
    private string detail = string.Empty;

    [ObservableProperty]
    private string clockText = string.Empty;

    /// <summary>How far the current segment (round, rest, warm-up or cooldown) has run, from 0 to 1; drives the timer ring.</summary>
    [ObservableProperty]
    private double clockProgress;

    /// <summary>The moves of the current combination, in order, highlighted karaoke style while the coach says them; empty outside a drill.</summary>
    [ObservableProperty]
    private IReadOnlyList<ComboPart> comboParts = [];

    /// <summary>How large the combination is written, smaller for a long one.</summary>
    [ObservableProperty]
    private ComboTextSize comboSize;

    /// <summary>Whether the workout holds a combination so long that the ring makes room for it, for the whole workout so that the screen does not jump.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(UsesCompactRing))]
    private bool hasLongCombos;

    /// <summary>Whether the timer ring is drawn smaller to make room: in a workout with very long combinations.</summary>
    public bool UsesCompactRing => HasLongCombos;

    [ObservableProperty]
    private string paceText = string.Empty;

    [ObservableProperty]
    private PaceTone paceTone = PaceTone.Nominal;

    [ObservableProperty]
    private bool isPaused;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowControls))]
    [NotifyPropertyChangedFor(nameof(CanSwitchCueStyle))]
    [NotifyPropertyChangedFor(nameof(CanOpenSettings))]
    [NotifyPropertyChangedFor(nameof(ShowWarmUpExplanation))]
    [NotifyPropertyChangedFor(nameof(ShowRestScreen))]
    [NotifyPropertyChangedFor(nameof(ShowWorkoutScreen))]
    private bool isFinished;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowControls))]
    [NotifyPropertyChangedFor(nameof(CanSwitchCueStyle))]
    [NotifyPropertyChangedFor(nameof(CanOpenSettings))]
    [NotifyPropertyChangedFor(nameof(ShowWarmUpExplanation))]
    [NotifyPropertyChangedFor(nameof(ShowRestScreen))]
    [NotifyPropertyChangedFor(nameof(ShowWorkoutScreen))]
    private bool hasFailed;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowControls))]
    [NotifyPropertyChangedFor(nameof(CanSwitchCueStyle))]
    [NotifyPropertyChangedFor(nameof(CanOpenSettings))]
    [NotifyPropertyChangedFor(nameof(ShowWarmUpExplanation))]
    [NotifyPropertyChangedFor(nameof(ShowRestScreen))]
    [NotifyPropertyChangedFor(nameof(ShowWorkoutScreen))]
    private bool hasWorkout;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowRestScreen))]
    [NotifyPropertyChangedFor(nameof(ShowWorkoutScreen))]
    private bool isResting;

    [ObservableProperty]
    private string pauseResumeText = string.Empty;

    [ObservableProperty]
    private bool canAdjustPace;

    /// <summary>Whether the engine is running the workout, as opposed to not started yet or ended.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanSwitchCueStyle))]
    [NotifyPropertyChangedFor(nameof(CanOpenSettings))]
    private bool isRunUnderWay;

    /// <summary>The label of that button: the way the coach is calling punches now.</summary>
    [ObservableProperty]
    private string cueStyleText = string.Empty;

    [ObservableProperty]
    private bool canSkip;

    /// <summary>The label of the skip button.</summary>
    [ObservableProperty]
    private string skipText = string.Empty;

    /// <summary>Creates the view model.</summary>
    public ActiveWorkoutViewModel(ActiveWorkoutCoordinator workout, WorkoutHistoryService history, WorkoutLaunchService launcher, ActiveWorkoutTexts texts, WorkoutTexts workoutTexts, IAppNavigationService navigation, IAlertDisplay alerts, IAppLogger logger, TimeProvider time, WarmUpExplanationService? warmUpExplanation = null, IAdRegistry? adRegistry = null, PerformanceTimeService? performanceTime = null, CommandSpacingService? commandSpacing = null, VoiceSpeedService? voiceSpeed = null)
    {
        _workout = workout;
        _history = history;
        _launcher = launcher;
        _texts = texts;
        _workoutTexts = workoutTexts;
        _navigation = navigation;
        _alerts = alerts;
        _logger = logger;
        _time = time;
        _warmUpExplanation = warmUpExplanation;
        _adRegistry = adRegistry;
        _performanceTime = performanceTime;
        _commandSpacing = commandSpacing;
        _voiceSpeed = voiceSpeed;
        _savedWarmUpExplanation = warmUpExplanation?.Handle(new GetWarmUpExplanationQuery()) ?? true;
        WarmUpExplanationEnabled = _savedWarmUpExplanation;
    }

    /// <summary>True while the live controls (pause, pace, skip, end) are offered: a workout is loaded and has not ended or failed.</summary>
    public bool ShowControls => HasWorkout && !IsFinished && !HasFailed;

    /// <summary>Whether the dedicated rest screen is visible.</summary>
    public bool ShowRestScreen => IsResting && ShowControls;

    /// <summary>Whether the regular workout or completed-workout presentation is visible.</summary>
    public bool ShowWorkoutScreen => !ShowRestScreen;

#if CCW_ADS_ADMOB
    /// <summary>Whether this build has a configured AdMob banner unit for the rest screen.</summary>
    public bool CanShowRestBanner => true;
#else
    /// <summary>This build does not have a configured rest-screen banner unit.</summary>
    public bool CanShowRestBanner => false;
#endif

    /// <summary>Whether the button that switches between names and numbers is offered: a run is under way and the live controls are shown.</summary>
    public bool CanSwitchCueStyle => ShowControls && IsRunUnderWay;

    /// <summary>Whether settings can open during a run or from its completed workout page, without interrupting the closing announcement.</summary>
    public bool CanOpenSettings => (ShowControls && IsRunUnderWay) || IsFinished;

    /// <summary>Whether the explanation preference can be changed during the warm-up phase.</summary>
    public bool ShowWarmUpExplanation => ShowControls && IsWarmUp && _warmUpExplanation is not null;

    /// <summary>The summary of the finished run; null while it runs.</summary>
    public WorkoutRunSummary? Summary { get; private set; }

    /// <summary>
    /// Starts the pending workout and follows it until it ends. Safe to call each time the page appears: only the first call starts anything. Failures are
    /// logged and shown as <see cref="HasFailed"/> instead of crashing the page.
    /// </summary>
    [RelayCommand]
    private async Task LoadAsync()
    {
        if (_started)
        {
            return;
        }

        _started = true;
        RefreshTimingSettings();
        SyncWarmUpExplanationPreference();
        var plan = _launcher.Pending;
        WorkoutCheckpoint? recoveredCheckpoint = null;
        if (plan is null)
        {
            var recovery = await ResolveWorkoutAsync(null);
            plan = recovery.Plan;
            recoveredCheckpoint = recovery.Checkpoint;
            if (plan is null)
            {
                Headline = _texts.NoWorkout;
                return;
            }
        }

        _plan = plan;
        _blocks = PureWorkoutTimeline.Blocks(plan);
        HasLongCombos = _blocks.SelectMany(block => block.Round.Drills).Any(drill => PureComboDisplay.SizeOf(_workoutTexts.MoveNames(drill)) == ComboTextSize.Small);
        HasWorkout = true;
        PauseResumeText = _texts.PauseResume(false);
        WorkoutTitle = _workoutTexts.ObjectiveName(plan.Objective);
        await RunAsync(plan, recoveredCheckpoint);
    }

    private async Task RunAsync(WorkoutPlan plan, WorkoutCheckpoint? recoveredCheckpoint = null)
    {
        using var refresh = new CancellationTokenSource();
        Task? ticker = null;
        _workout.SnapshotChanged += OnSnapshotChanged;
        try
        {
            var recovery = recoveredCheckpoint is null
                ? await ResolveWorkoutAsync(plan)
                : (Plan: plan, Checkpoint: recoveredCheckpoint);
            if (recovery.Plan is null)
            {
                Headline = _texts.NoWorkout;
                HasWorkout = false;
                return;
            }

            plan = recovery.Plan;
            if (!ReferenceEquals(_plan, plan))
            {
                _plan = plan;
                _blocks = PureWorkoutTimeline.Blocks(plan);
                HasLongCombos = _blocks.SelectMany(block => block.Round.Drills).Any(drill => PureComboDisplay.SizeOf(_workoutTexts.MoveNames(drill)) == ComboTextSize.Small);
                WorkoutTitle = _workoutTexts.ObjectiveName(plan.Objective);
            }

            var checkpoint = recovery.Checkpoint;
            var run = _workout.StartAsync(plan, checkpoint, CancellationToken.None);
            ticker = TickAsync(refresh.Token);
            _completionInterstitialPreparation = PrepareWorkoutCompletionInterstitialAsync();
            Refresh();
            var summary = await run;
            if (summary.FinalState == WorkoutExecutionState.Completed)
            {
                await ShowWorkoutCompletionInterstitialAsync();
            }

            Summary = summary;
            Refresh();
            IsFinished = true;
            _logger.Info(LogCategory, $"Workout ended: {Summary.FinalState}, recorded: {Summary.HistoryRecorded}");
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _logger.Error(LogCategory, "The workout run failed.", exception);
            HasFailed = true;
        }
        finally
        {
            await refresh.CancelAsync();
            if (ticker is not null)
            {
                await ticker;
            }

            _workout.SnapshotChanged -= OnSnapshotChanged;
        }
    }

    private async Task TickAsync(CancellationToken cancellationToken)
    {
        using var timer = new PeriodicTimer(RefreshInterval, _time);
        try
        {
            while (await timer.WaitForNextTickAsync(cancellationToken))
            {
                Refresh();
            }
        }
        catch (OperationCanceledException)
        {
            // The run ended; the final refresh is done by the caller.
        }
    }

    private void OnSnapshotChanged(object? sender, WorkoutExecutionSnapshot snapshot)
    {
        if (_ui is null)
        {
            Refresh();
        }
        else
        {
            _ui.Post(_ => Refresh(), null);
        }
    }

    private void Refresh()
    {
        if (_plan is null || _workout.Snapshot is not { } snapshot)
        {
            return;
        }

        var live = snapshot.State is WorkoutExecutionState.Active or WorkoutExecutionState.Resting;
        Headline = _texts.Headline(snapshot, _plan);
        var effectiveState = snapshot.State == WorkoutExecutionState.Paused ? snapshot.PausedFrom : snapshot.State;
        IsResting = effectiveState == WorkoutExecutionState.Resting;
        IsWarmUp = snapshot.BlockKind == WorkoutBlockKind.WarmUp && effectiveState == WorkoutExecutionState.Active;
        Detail = _texts.Detail(snapshot, _plan);
        ClockText = snapshot.State == WorkoutExecutionState.Preparing
            ? string.Empty
            : PureActiveWorkoutDisplay.FormatClock(snapshot.State is WorkoutExecutionState.Completed or WorkoutExecutionState.Interrupted
                ? snapshot.TrainingElapsed
                : PureActiveWorkoutDisplay.Remaining(snapshot.SegmentElapsed, snapshot.SegmentDuration));
        ClockProgress = snapshot.State switch
        {
            WorkoutExecutionState.Preparing => 0,
            WorkoutExecutionState.Completed or WorkoutExecutionState.Interrupted => 1,
            _ => PureActiveWorkoutDisplay.Progress(snapshot.SegmentElapsed, snapshot.SegmentDuration),
        };
        ShowCombo(snapshot);
        var tempoPercent = _performanceTime is null || _commandSpacing is null || _voiceSpeed is null
            ? snapshot.PacePercent
            : PureWorkoutTempo.CalculatePercent(snapshot.PacePercent, _performanceTimeMultiplierPercent,
                _commandSpacingMilliseconds, _voiceSpeedPercent);
        PaceText = _texts.Pace(tempoPercent);
        PaceTone = PureActiveWorkoutDisplay.ToneOf(tempoPercent);
        IsPaused = snapshot.State == WorkoutExecutionState.Paused;
        IsRunUnderWay = snapshot.State is not (WorkoutExecutionState.Completed or WorkoutExecutionState.Interrupted);
        CueStyleText = _texts.CueStyle(snapshot.CueStyle);
        CanAdjustPace = live;
        CanSkip = snapshot.State is WorkoutExecutionState.Active or WorkoutExecutionState.Resting && snapshot.BlockIndex >= 0;
        // A paused workout keeps the label of what was running: the pause itself does not say whether that was a rest.
        if (snapshot.State != WorkoutExecutionState.Paused || SkipText.Length == 0)
        {
            SkipText = _texts.Skip(snapshot.State, snapshot.BlockKind);
        }
        PauseResumeText = _texts.PauseResume(IsPaused);
    }

    private async Task ShowWorkoutCompletionInterstitialAsync()
    {
        if (_adRegistry is null)
        {
            return;
        }

        try
        {
            if (_completionInterstitialPreparation is not { IsCompletedSuccessfully: true } preparation || !preparation.Result)
            {
                return;
            }

            // Keep the summary behind the full-screen ad until the provider returns; an arbitrary timeout could expose a late ad over it.
            await _adRegistry.ShowAsync(Ccw.Sports.BoxingTrainer.CompositionRoot.AdSlots.WorkoutComplete, AdRequestOrigin.Unsolicited);
        }
        catch (Exception exception)
        {
            _logger.Error(LogCategory, "The workout completion interstitial could not be shown; continuing to the workout summary.", exception);
        }
    }

    private async Task<bool> PrepareWorkoutCompletionInterstitialAsync()
    {
        if (_adRegistry is null)
        {
            return false;
        }

        try
        {
            return await _adRegistry.PrepareAsync(Ccw.Sports.BoxingTrainer.CompositionRoot.AdSlots.WorkoutComplete);
        }
        catch (Exception exception)
        {
            _logger.Error(LogCategory, "The workout completion interstitial could not be prepared.", exception);
            return false;
        }
    }

    /// <summary>
    /// Offers a matching or recoverable saved plan; declining discards it and keeps <paramref name="pendingPlan"/> (the selected plan, or none when the page was
    /// opened without one). When the checkpoint's exact snapshot is unavailable, <paramref name="pendingPlan"/> starts and the stale checkpoint is discarded; with
    /// no selected plan a checkpoint that names no history entry is left alone. A storage failure leaves the checkpoint intact so recovery can be retried.
    /// Legacy execution plans are discarded without asking.
    /// </summary>
    private async Task<(WorkoutPlan? Plan, WorkoutCheckpoint? Checkpoint)> ResolveWorkoutAsync(WorkoutPlan? pendingPlan)
    {
        try
        {
            var checkpoint = await _workout.PendingCheckpointAsync(CancellationToken.None);
            var entries = await ReconcileProvisionalHistoryAsync(checkpoint);
            if (checkpoint is null || (pendingPlan is null && checkpoint.HistoryEntryId is null))
            {
                return (pendingPlan, null);
            }

            var candidate = checkpoint.HistoryEntryId is { } historyEntryId
                ? entries.FirstOrDefault(entry => entry.Id == historyEntryId)?.Plan
                : null;
            if (candidate is null || candidate.Id != checkpoint.WorkoutPlanId)
            {
                _logger.Error(LogCategory, "A workout checkpoint exists, but its exact plan snapshot is unavailable; starting the selected workout instead.", null);
                await AbandonCheckpointAsync(checkpoint);
                return (pendingPlan, null);
            }

            if (PureWorkoutStyle.HasLegacyExecutionStyle(candidate))
            {
                await AbandonCheckpointAsync(checkpoint);
                return (pendingPlan, null);
            }

            var dialog = _texts.RecoverDialog;
            if (await _alerts.ConfirmAsync(dialog.Title, RecoveryMessage(dialog.Message, candidate), dialog.Continue, dialog.StartOver))
            {
                return (candidate, checkpoint);
            }

            await AbandonCheckpointAsync(checkpoint);
            return (pendingPlan, null);
        }
        catch (Exception exception) when (exception is UserDataStoreException or DomainValidationException)
        {
            _logger.Error(LogCategory, "Workout recovery could not be checked; retaining the checkpoint so it can be retried.", exception);
            HasFailed = true;

            return (null, null);
        }
    }

    private async Task<IReadOnlyList<WorkoutHistoryEntry>> ReconcileProvisionalHistoryAsync(WorkoutCheckpoint? activeCheckpoint)
    {
        try
        {
            await _history.Handle(new ReconcileProvisionalWorkoutHistoryCommand(null, activeCheckpoint?.HistoryEntryId), CancellationToken.None);
        }
        catch (Exception exception) when (exception is UserDataStoreException or DomainValidationException)
        {
            _logger.Error(LogCategory, "An orphaned workout history entry could not be finalized.", exception);
        }

        return await _history.Handle(new GetWorkoutHistoryQuery(IncludeProvisional: true), CancellationToken.None);
    }

    private async Task AbandonCheckpointAsync(WorkoutCheckpoint checkpoint)
    {
        await _history.Handle(new FinalizeAbandonedCheckpointHistoryCommand(checkpoint), CancellationToken.None);
        await _workout.DiscardCheckpointAsync(CancellationToken.None);
    }

    private string RecoveryMessage(string message, WorkoutPlan plan) =>
        $"{message}\n\n{_workoutTexts.ObjectiveName(plan.Objective)} · {_workoutTexts.SportSummary(plan)}";

    private void ShowCombo(WorkoutExecutionSnapshot snapshot)
    {
        IReadOnlyList<string> moves = snapshot.State == WorkoutExecutionState.Active && snapshot.DrillIndex >= 0 && snapshot.BlockIndex >= 0
            ? PureComboDisplay.Called(_workoutTexts.MoveNames(_blocks[snapshot.BlockIndex].Round.Drills[snapshot.DrillIndex], snapshot.CueStyle, snapshot.Stance), snapshot.CalledMoves)
            : [];
        ComboSize = PureComboDisplay.SizeOf(moves);

        // The screen is refreshed several times a second; the label is rebuilt only when something it shows changed.
        var parts = PureComboDisplay.Parts(moves, snapshot.SpokenMove);
        if (!ComboParts.SequenceEqual(parts))
        {
            ComboParts = parts;
        }
    }

    [RelayCommand]
    private void PauseOrResume()
    {
        _logger.Info(LogCategory, IsPaused ? "UserAction: Resume" : "UserAction: Pause");
        _ = IsPaused ? _workout.Resume() : _workout.Pause();
        Refresh();
    }

    /// <summary>
    /// The cogwheel: pauses a running workout (one the user paused already stays paused) and opens the training settings. <see cref="ResumeAfterSettingsCommand"/> carries on
    /// when the workout screen is shown again.
    /// </summary>
    [RelayCommand]
    private async Task OpenSettingsAsync()
    {
        if (_settingsOpen || !CanOpenSettings)
        {
            return;
        }

        _logger.Info(LogCategory, "UserAction: OpenSettings");
        _settingsOpen = true;
        _pausedForSettings = !IsPaused && _workout.Pause();
        Refresh();
        try
        {
            await _navigation.NavigateToTrainingSettingsAsync();
        }
        catch
        {
            ResumeAfterSettings();
            throw;
        }
    }

    /// <summary>After the settings were open: applies the saved coach settings to the workout and resumes it when the cogwheel paused it. Does nothing when settings are not open.</summary>
    [RelayCommand]
    private void ResumeAfterSettings()
    {
        if (!_settingsOpen)
        {
            return;
        }

        _settingsOpen = false;
        SyncWarmUpExplanationPreference();
        RefreshTimingSettings();
        _ = _workout.RefreshSettings();
        if (_pausedForSettings)
        {
            _pausedForSettings = false;
            _logger.Info(LogCategory, "Resume after settings");
            _ = _workout.Resume();
        }

        Refresh();
    }

    private void RefreshTimingSettings()
    {
        if (_performanceTime is null || _commandSpacing is null || _voiceSpeed is null)
        {
            return;
        }

        _performanceTimeMultiplierPercent = _performanceTime.Handle(new GetPerformanceTimeMultiplierQuery());
        _commandSpacingMilliseconds = _commandSpacing.Handle(new GetCommandSpacingQuery());
        _voiceSpeedPercent = _voiceSpeed.Handle(new GetVoiceSpeedQuery());
    }

    [RelayCommand]
    private void ToggleCueStyle()
    {
        _logger.Info(LogCategory, "UserAction: ToggleCueStyle");
        _ = _workout.ToggleCueStyle();
        Refresh();
    }

    partial void OnWarmUpExplanationEnabledChanged(bool value)
    {
        if (_syncingWarmUpExplanation || !ShowWarmUpExplanation || _warmUpExplanation is null)
        {
            return;
        }

        _logger.Info(LogCategory, "UserAction: ToggleWarmUpExplanation");
        try
        {
            _warmUpExplanation.Handle(new SaveWarmUpExplanationCommand(value));
            _savedWarmUpExplanation = value;
        }
        catch (Exception exception)
        {
            _logger.Error(LogCategory, "Saving the warm-up explanation choice failed.", exception);
            _syncingWarmUpExplanation = true;
            try
            {
                WarmUpExplanationEnabled = _savedWarmUpExplanation;
            }
            finally
            {
                _syncingWarmUpExplanation = false;
            }

            return;
        }

        _workout.RefreshSettings();
    }

    private void SyncWarmUpExplanationPreference()
    {
        if (_warmUpExplanation is null)
        {
            return;
        }

        var saved = _warmUpExplanation.Handle(new GetWarmUpExplanationQuery());
        _savedWarmUpExplanation = saved;
        if (WarmUpExplanationEnabled == saved)
        {
            return;
        }

        _syncingWarmUpExplanation = true;
        try
        {
            WarmUpExplanationEnabled = saved;
        }
        finally
        {
            _syncingWarmUpExplanation = false;
        }
    }

    [RelayCommand]
    private void Slower()
    {
        _logger.Info(LogCategory, "UserAction: Slower");
        _ = _workout.Slower();
        Refresh();
    }

    [RelayCommand]
    private void Faster()
    {
        _logger.Info(LogCategory, "UserAction: Faster");
        _ = _workout.Faster();
        Refresh();
    }

    [RelayCommand]
    private void Skip()
    {
        _logger.Info(LogCategory, "UserAction: Skip");
        _ = _workout.Skip();
        Refresh();
    }

    /// <summary>
    /// The End button and the back action. While the workout runs it pauses the workout and asks for confirmation before anything is ended, so a stray tap or an
    /// accidental back gesture can never cancel a session; declining carries on. After the workout ended, failed or without a workout it simply leaves the screen.
    /// </summary>
    [RelayCommand]
    private async Task EndAsync()
    {
        if (!ShowControls)
        {
            await CloseAsync();
            return;
        }

        if (_ending || !_workout.RequestStop())
        {
            return;
        }

        _ending = true;
        try
        {
            _logger.Info(LogCategory, "UserAction: End");
            Refresh();
            var dialog = _texts.EndDialog;
            if (await _alerts.ConfirmAsync(dialog.Title, dialog.Message, dialog.Confirm, dialog.Cancel))
            {
                _ = _workout.ConfirmStop();
            }
            else
            {
                _ = _workout.CancelStop();
            }

            Refresh();
        }
        finally
        {
            _ending = false;
        }
    }

    /// <summary>
    /// The Done button after the workout ended: opens the survey about the recorded session, or just leaves when nothing was recorded or the workout was
    /// ended before half of it, which is too little to ask how it was.
    /// </summary>
    [RelayCommand]
    private Task CloseAsync() =>
        Summary is { HistoryEntryId: { } entryId, EndedBeforeHalf: false } ? _navigation.NavigateToSurveyAsync(entryId) : _navigation.NavigateBackAsync();
}
