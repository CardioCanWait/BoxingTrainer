using Ccw.Boxing.BoxingTrainer.Application.Features.Execution;
using Ccw.Boxing.BoxingTrainer.Domain.Execution;
using Ccw.Boxing.BoxingTrainer.Domain.Workouts;
using Ccw.Boxing.BoxingTrainer.Maui.UiServices.Workout;
using Ccw.Boxing.BoxingTrainer.Primitives.Features.Execution;
using Ccw.Foundation.Logging.Abstractions;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Ccw.Boxing.BoxingTrainer.Maui.Features.ActiveWorkout.ViewModels;

/// <summary>
/// View model of the active workout screen. It starts the plan handed over through <see cref="WorkoutLaunchService"/> on the execution engine (through
/// <see cref="ActiveWorkoutCoordinator"/>), shows what the engine reports (status headline, countdown, current combination, pace) and forwards the large
/// Pause/Resume, Slower, Faster and Skip buttons. The countdown is read live from the engine several times a second, and also whenever the engine reports a
/// change, so state changes appear at once. Values are always assigned on the thread that created the view model (the UI thread in the app).
/// </summary>
public partial class ActiveWorkoutViewModel : ObservableObject
{
    private const string LogCategory = "ActiveWorkout";
    private static readonly TimeSpan RefreshInterval = TimeSpan.FromMilliseconds(250);

    private readonly ActiveWorkoutCoordinator _workout;
    private readonly WorkoutLaunchService _launcher;
    private readonly ActiveWorkoutTexts _texts;
    private readonly WorkoutTexts _workoutTexts;
    private readonly IAppLogger _logger;
    private readonly TimeProvider _time;
    private readonly SynchronizationContext? _ui = SynchronizationContext.Current;
    private WorkoutPlan? _plan;
    private IReadOnlyList<WorkoutBlock> _blocks = [];
    private bool _started;

    [ObservableProperty]
    private string workoutTitle = string.Empty;

    [ObservableProperty]
    private string headline = string.Empty;

    [ObservableProperty]
    private string detail = string.Empty;

    [ObservableProperty]
    private string clockText = string.Empty;

    [ObservableProperty]
    private string elapsedText = string.Empty;

    [ObservableProperty]
    private string comboText = string.Empty;

    [ObservableProperty]
    private string paceText = string.Empty;

    [ObservableProperty]
    private PaceTone paceTone = PaceTone.Nominal;

    [ObservableProperty]
    private bool isPaused;

    [ObservableProperty]
    private bool isFinished;

    [ObservableProperty]
    private bool hasFailed;

    [ObservableProperty]
    private bool canAdjustPace;

    [ObservableProperty]
    private bool canSkip;

    /// <summary>Creates the view model.</summary>
    public ActiveWorkoutViewModel(ActiveWorkoutCoordinator workout, WorkoutLaunchService launcher, ActiveWorkoutTexts texts, WorkoutTexts workoutTexts, IAppLogger logger, TimeProvider time)
    {
        _workout = workout;
        _launcher = launcher;
        _texts = texts;
        _workoutTexts = workoutTexts;
        _logger = logger;
        _time = time;
    }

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
        if (_launcher.Pending is not { } plan)
        {
            Headline = _texts.NoWorkout;
            return;
        }

        _plan = plan;
        _blocks = PureWorkoutTimeline.Blocks(plan);
        WorkoutTitle = _workoutTexts.CreateCard(plan).Title;
        await RunAsync(plan);
    }

    private async Task RunAsync(WorkoutPlan plan)
    {
        using var refresh = new CancellationTokenSource();
        _workout.SnapshotChanged += OnSnapshotChanged;
        try
        {
            var run = _workout.StartAsync(plan, null, CancellationToken.None);
            var ticker = TickAsync(refresh.Token);
            Refresh();
            Summary = await run;
            await refresh.CancelAsync();
            await ticker;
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
        Detail = _texts.Detail(snapshot, _plan);
        ClockText = snapshot.State == WorkoutExecutionState.Preparing
            ? string.Empty
            : PureActiveWorkoutDisplay.FormatClock(snapshot.State is WorkoutExecutionState.Completed or WorkoutExecutionState.Interrupted
                ? snapshot.TrainingElapsed
                : PureActiveWorkoutDisplay.Remaining(snapshot.SegmentElapsed, snapshot.SegmentDuration));
        ElapsedText = PureActiveWorkoutDisplay.FormatClock(snapshot.TrainingElapsed);
        ComboText = CurrentCombo(snapshot);
        PaceText = _texts.Pace(snapshot.PacePercent);
        PaceTone = PureActiveWorkoutDisplay.ToneOf(snapshot.PacePercent);
        IsPaused = snapshot.State == WorkoutExecutionState.Paused;
        CanAdjustPace = live;
        CanSkip = snapshot.State == WorkoutExecutionState.Active && snapshot.DrillIndex >= 0;
    }

    private string CurrentCombo(WorkoutExecutionSnapshot snapshot) =>
        snapshot.State == WorkoutExecutionState.Active && snapshot.DrillIndex >= 0 && snapshot.BlockIndex >= 0
            ? PureActiveWorkoutDisplay.ComboText(_blocks[snapshot.BlockIndex].Round.Drills[snapshot.DrillIndex])
            : string.Empty;

    [RelayCommand]
    private void PauseOrResume()
    {
        _logger.Info(LogCategory, IsPaused ? "UserAction: Resume" : "UserAction: Pause");
        _ = IsPaused ? _workout.Resume() : _workout.Pause();
        Refresh();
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
    private void SkipDrill()
    {
        _logger.Info(LogCategory, "UserAction: SkipDrill");
        _ = _workout.SkipDrill();
        Refresh();
    }
}
