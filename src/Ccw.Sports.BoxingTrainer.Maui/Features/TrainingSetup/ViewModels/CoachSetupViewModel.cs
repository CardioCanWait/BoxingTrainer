using Ccw.Foundation.Logging.Abstractions;
using Ccw.Sports.BoxingTrainer.Application.Features.Adaptation.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Adaptation.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Adaptation.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Execution.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Execution.Commands;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;
using Ccw.Sports.BoxingTrainer.Application.Features.Audio.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Audio.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Audio.Services;
using Ccw.Sports.BoxingTrainer.Domain.Audio;
using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Navigation;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Execution;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Ccw.Sports.BoxingTrainer.Maui.Features.TrainingSetup.ViewModels;

/// <summary>
/// The coach choices shared by the setup tour and the training settings page: whether moves are called by name or by punch number (saved at once through
/// <see cref="VoiceCueStyleService"/>), the coach voice (<see cref="VoiceSelectionService"/>), a short sample of both (<see cref="VoiceSampleService"/>), the saved pause between commands (<see cref="CommandSpacingViewModel"/>), the saved voice speed (<see cref="VoiceSpeedViewModel"/>), the saved combination performance-time multiplier (<see cref="PerformanceTimeViewModel"/>) and the
/// punch guide pop-up opened through <see cref="IAppNavigationService"/>. Voice picks are saved one after another so the latest wins, and voices that cannot
/// be loaded can be loaded again.
/// </summary>
public partial class CoachSetupViewModel(
    VoiceCueStyleService style,
    VoiceSelectionService voices,
    VoiceSampleService samples,
    CommandSpacingViewModel commandSpacing,
    VoiceSpeedViewModel voiceSpeed,
    PerformanceTimeViewModel performanceTime,
    IAppNavigationService navigation,
    WorkoutExecutionService execution,
    FeedbackAdaptationService adaptation,
    ActiveWorkoutTexts texts,
    IAppLogger logger) : ObservableObject
{
    private const string LogCategory = "CoachSetup";

    /// <summary>The saved pause between spoken commands, shown with the voice options.</summary>
    public CommandSpacingViewModel CommandSpacing { get; } = commandSpacing;

    /// <summary>The saved speed of spoken commands, shown under the pause between them.</summary>
    public VoiceSpeedViewModel VoiceSpeed { get; } = voiceSpeed;

    /// <summary>The saved multiplier applied to strike-specific combination performance timing.</summary>
    public PerformanceTimeViewModel PerformanceTime { get; } = performanceTime;

    [ObservableProperty]
    private string paceText = string.Empty;

    private int _pace = PurePaceLadder.NominalPercent;

    private readonly object _tempoSaveSync = new();
    private readonly SemaphoreSlim _tempoCommitGate = new(1, 1);
    private bool _updatingPace;
    private bool _updatingTempoSlider;
    private double _tempoSliderPosition = 100;
    private CancellationTokenSource? _tempoSaveCancellation;
    private long _tempoGeneration;

    /// <summary>The overall tempo slider, synchronized with timing fine-tuning and the workout pace.</summary>
    public double TempoSliderPosition
    {
        get => _tempoSliderPosition;
        set
        {
            if (Math.Abs(value - _tempoSliderPosition) <= double.Epsilon)
            {
                return;
            }

            _tempoSliderPosition = value;
            OnPropertyChanged();
            if (!_updatingTempoSlider)
            {
                ApplyTempoSlider(value);
            }
        }
    }

    /// <summary>The overall tempo produced by the workout pace and the three fine-tuning controls.</summary>
    public int TempoPercent => PureWorkoutTempo.CalculatePercent(_pace, PerformanceTime.MultiplierPercent,
        CommandSpacing.PauseMilliseconds, VoiceSpeed.SpeedPercent);

    /// <summary>The slowest overall tempo reachable with the current fine-tuning settings.</summary>
    public int TempoSliderMinimum => PureWorkoutTempo.MinimumReachablePercent(PerformanceTime.MultiplierPercent,
        CommandSpacing.PauseMilliseconds, VoiceSpeed.SpeedPercent);

    /// <summary>The fastest overall tempo reachable with the current fine-tuning settings.</summary>
    public int TempoSliderMaximum => PureWorkoutTempo.MaximumReachablePercent(PerformanceTime.MultiplierPercent,
        CommandSpacing.PauseMilliseconds, VoiceSpeed.SpeedPercent);

    private void TimingChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs args)
    {
        if (_updatingPace || args.PropertyName is not (nameof(PerformanceTimeViewModel.MultiplierPercent)
            or nameof(CommandSpacingViewModel.PauseMilliseconds)
            or nameof(VoiceSpeedViewModel.SpeedPercent)))
        {
            return;
        }

        PaceText = texts.Pace(TempoPercent);
        RefreshTempoSlider();
    }

    /// <summary>Displays the workout pace beside its effect on each saved setting.</summary>
    private void SetPace(int pacePercent)
    {
        _pace = pacePercent;
        PaceText = texts.Pace(TempoPercent);
        _updatingPace = true;
        try
        {
            PerformanceTime.SetPace(pacePercent);
            CommandSpacing.SetPace(pacePercent);
            VoiceSpeed.SetPace(pacePercent);
        }
        finally
        {
            _updatingPace = false;
        }

        RefreshTempoSlider();
    }

    private void RefreshTempoSlider()
    {
        _updatingTempoSlider = true;
        try
        {
            OnPropertyChanged(nameof(TempoPercent));
            OnPropertyChanged(nameof(TempoSliderMinimum));
            OnPropertyChanged(nameof(TempoSliderMaximum));
            TempoSliderPosition = Math.Clamp(TempoPercent, TempoSliderMinimum, TempoSliderMaximum);
        }
        finally
        {
            _updatingTempoSlider = false;
        }
    }

    /// <summary>Updates the workout pace from the overall tempo slider so speech and every pause change together.</summary>
    private void ApplyTempoSlider(double tempoPercent)
    {
        var target = Math.Clamp((int)Math.Round(tempoPercent, MidpointRounding.AwayFromZero), TempoSliderMinimum, TempoSliderMaximum);
        var pace = PureWorkoutTempo.FindPacePercent(target, PerformanceTime.MultiplierPercent,
            CommandSpacing.PauseMilliseconds, VoiceSpeed.SpeedPercent);
        if (pace == _pace)
        {
            return;
        }

        SetPace(pace);
        if (execution.IsRunning)
        {
            _ = execution.Handle(new PreviewWorkoutPaceCommand(pace));
        }

        HasSaveFailed = false;
        var cancellation = new CancellationTokenSource();
        lock (_tempoSaveSync)
        {
            _tempoGeneration++;
            _tempoSaveCancellation?.Cancel();
            _tempoSaveCancellation = cancellation;
        }

        _ = SaveTempoAfterPauseAsync(cancellation);
    }

    /// <summary>Commits the selected pace when the slider settles, including track taps and accessibility changes.</summary>
    [RelayCommand]
    private async Task SaveTempoAsync()
    {
        CancelPendingTempoSave();
        await CommitTempoAsync(CurrentTempoGeneration());
    }

    private async Task SaveTempoAfterPauseAsync(CancellationTokenSource cancellation)
    {
        try
        {
            await Task.Delay(TimeSpan.FromMilliseconds(250), cancellation.Token);
            long generation;
            lock (_tempoSaveSync)
            {
                if (!ReferenceEquals(_tempoSaveCancellation, cancellation))
                {
                    return;
                }

                generation = _tempoGeneration;
            }

            await CommitTempoAsync(generation);
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
            // A later slider value owns the commit.
        }
        finally
        {
            lock (_tempoSaveSync)
            {
                if (ReferenceEquals(_tempoSaveCancellation, cancellation))
                {
                    _tempoSaveCancellation = null;
                }

                cancellation.Dispose();
            }
        }
    }

    private void CancelPendingTempoSave()
    {
        lock (_tempoSaveSync)
        {
            _tempoGeneration++;
            var cancellation = _tempoSaveCancellation;
            _tempoSaveCancellation = null;
            cancellation?.Cancel();
        }
    }

    private long CurrentTempoGeneration()
    {
        lock (_tempoSaveSync)
        {
            return _tempoGeneration;
        }
    }

    private async Task CommitTempoAsync(long generation)
    {
        await _tempoCommitGate.WaitAsync();
        try
        {
            lock (_tempoSaveSync)
            {
                if (generation != _tempoGeneration)
                {
                    return;
                }
            }

            if (execution.IsRunning)
            {
                _ = execution.Handle(new SetWorkoutPaceCommand(_pace));
            }
            else
            {
                await adaptation.Handle(new SetStartingPaceCommand(_pace));
            }
        }
        catch (Exception exception)
        {
            logger.Error(LogCategory, "Unable to save the selected tempo.", exception);
            HasSaveFailed = true;
        }
        finally
        {
            _tempoCommitGate.Release();
        }
    }

    [RelayCommand]
    private async Task ResetTiming()
    {
        HasSaveFailed = false;
        PerformanceTime.LoadCommand.Execute(null);
        CommandSpacing.LoadCommand.Execute(null);
        VoiceSpeed.LoadCommand.Execute(null);
        SetPace(PurePaceLadder.NominalPercent);
        PerformanceTime.SliderPosition = PerformanceTimeMultiplier.DefaultPercent;
        CommandSpacing.SliderPosition = PureCommandSpacing.DefaultMilliseconds;
        VoiceSpeed.SliderPosition = PureVoiceSpeed.DefaultPercent;
        CancelPendingTempoSave();
        await CommitTempoAsync(CurrentTempoGeneration());
        HasSaveFailed |= PerformanceTime.HasSaveFailed || CommandSpacing.HasSaveFailed || VoiceSpeed.HasSaveFailed;
        if (execution.IsRunning)
        {
            _ = execution.Handle(new SetWorkoutPaceCommand(PurePaceLadder.NominalPercent));
        }
    }

    private TechniqueCueStyle _cueStyle = style.Handle(new GetVoiceCueStyleQuery());
    private string _savedVoiceId = string.Empty;
    private string _pickedVoiceId = string.Empty;
    private Task _savingVoice = Task.CompletedTask;
    private int _picks;

    [ObservableProperty]
    private IReadOnlyList<VoiceOption> voiceOptions = [];

    [ObservableProperty]
    private bool hasSaveFailed;

    [ObservableProperty]
    private bool hasLoadFailed;

    [ObservableProperty]
    private bool showCommandSpacing;

    /// <summary>Whether moves are called by name; setting it to <see langword="true"/> chooses names.</summary>
    public bool IsNames
    {
        get => _cueStyle == TechniqueCueStyle.Names;
        set
        {
            if (value)
            {
                Choose(TechniqueCueStyle.Names);
            }
        }
    }

    /// <summary>Whether the six standard punches are called by number; setting it to <see langword="true"/> chooses numbers.</summary>
    public bool IsNumbers
    {
        get => _cueStyle == TechniqueCueStyle.Numbers;
        set
        {
            if (value)
            {
                Choose(TechniqueCueStyle.Numbers);
            }
        }
    }

    /// <summary>Completes when every voice pick made so far has been saved or has failed.</summary>
    public Task PendingSave => _savingVoice;

    [RelayCommand]
    private async Task LoadAsync()
    {
        CancelPendingTempoSave();
        HasSaveFailed = false;
        HasLoadFailed = false;
        Show(style.Handle(new GetVoiceCueStyleQuery()));
        CommandSpacing.LoadCommand.Execute(null);
        VoiceSpeed.LoadCommand.Execute(null);
        PerformanceTime.LoadCommand.Execute(null);
        if (ShowCommandSpacing)
        {
            foreach (SteppedSliderSettingViewModel slider in new SteppedSliderSettingViewModel[] { PerformanceTime, CommandSpacing, VoiceSpeed })
            {
                slider.PropertyChanged -= TimingChanged;
                slider.PropertyChanged += TimingChanged;
            }

            SetPace(execution.IsRunning && execution.Snapshot is { } live
                ? live.PacePercent
                : (await adaptation.Handle(new GetAdaptationProfileQuery())).PacePercent);
        }
        try
        {
            VoiceChoices choices;
            int seen;
            do
            {
                // A pick made while the voices are read would be overwritten by the older answer, so they are read again.
                seen = _picks;
                await _savingVoice;
                choices = await voices.Handle(new GetVoicesQuery(), CancellationToken.None);
            }
            while (seen != _picks);

            _savedVoiceId = _pickedVoiceId = choices.SelectedVoiceId;
            VoiceOptions = [.. choices.Voices.Select(v => new VoiceOption(v.VoiceId, v.Speaker, v.VoiceId == _savedVoiceId))];
        }
        catch (Exception exception)
        {
            logger.Error(LogCategory, "Loading the coach voices failed.", exception);
            VoiceOptions = [];
            HasLoadFailed = true;
        }
    }

    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task SelectVoiceAsync(VoiceOption? option)
    {
        if (option is null || option.VoiceId == _pickedVoiceId)
        {
            return Task.CompletedTask;
        }

        logger.Info(LogCategory, "UserAction: SelectVoice");
        HasSaveFailed = false;
        _pickedVoiceId = option.VoiceId;
        ShowVoice(option.VoiceId);
        _picks++;
        _savingVoice = SaveVoiceAsync(_savingVoice, option.VoiceId);
        return _savingVoice;
    }

    /// <summary>Stores a voice pick once the previous one is done; a failed latest pick selects the stored voice again.</summary>
    private async Task SaveVoiceAsync(Task previous, string voiceId)
    {
        await previous;
        try
        {
            await voices.Handle(new SelectVoiceCommand(voiceId), CancellationToken.None);
            _savedVoiceId = voiceId;
            HasSaveFailed = false;
        }
        catch (Exception exception)
        {
            logger.Error(LogCategory, "Saving the coach voice failed.", exception);
            HasSaveFailed = true;
            if (_pickedVoiceId == voiceId)
            {
                _pickedVoiceId = _savedVoiceId;
                ShowVoice(_savedVoiceId);
            }
        }
    }

    private void ShowVoice(string voiceId)
    {
        foreach (var offered in VoiceOptions)
        {
            offered.IsSelected = offered.VoiceId == voiceId;
        }
    }

    /// <summary>Plays the sample; tapping again replaces the one still playing.</summary>
    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task PlaySampleAsync()
    {
        logger.Info(LogCategory, "UserAction: PlayVoiceSample");
        await _savingVoice;
        try
        {
            await samples.Handle(new PlayVoiceSampleCommand(_pace), CancellationToken.None);
        }
        catch (OperationCanceledException exception)
        {
            logger.Info(LogCategory, $"The voice sample was replaced: {exception.Message}");
        }
        catch (Exception exception)
        {
            logger.Error(LogCategory, "Playing the voice sample failed.", exception);
        }
    }

    [RelayCommand]
    private Task OpenGuideAsync()
    {
        logger.Info(LogCategory, "UserAction: OpenPunchGuide");
        return navigation.ShowPunchGuideAsync();
    }

    private void Choose(TechniqueCueStyle chosen)
    {
        if (chosen == _cueStyle)
        {
            return;
        }

        logger.Info(LogCategory, $"UserAction: ChooseCueStyle {chosen}");
        HasSaveFailed = false;
        try
        {
            Show(style.Handle(new SaveVoiceCueStyleCommand(chosen)));
        }
        catch (Exception exception)
        {
            logger.Error(LogCategory, "Saving the way the coach calls moves failed.", exception);
            HasSaveFailed = true;
            Show(_cueStyle);
        }
    }

    private void Show(TechniqueCueStyle shown)
    {
        _cueStyle = shown;
        OnPropertyChanged(nameof(IsNames));
        OnPropertyChanged(nameof(IsNumbers));
    }
}
