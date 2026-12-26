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
/// <see cref="VoiceCueStyleService"/>), the coach voice (<see cref="VoiceSelectionService"/>), a short sample of both (<see cref="VoiceSampleService"/>), the saved pause between commands (<see cref="CommandSpacingViewModel"/>), the saved voice speed (<see cref="VoiceSpeedViewModel"/>), the saved silence after a call (<see cref="CallPauseBaseViewModel"/>, <see cref="CallPausePerStrikeViewModel"/>) and the
/// punch guide pop-up opened through <see cref="IAppNavigationService"/>. Voice picks are saved one after another so the latest wins, and voices that cannot
/// be loaded can be loaded again.
/// </summary>
public partial class CoachSetupViewModel(
    VoiceCueStyleService style,
    VoiceSelectionService voices,
    VoiceSampleService samples,
    CommandSpacingViewModel commandSpacing,
    VoiceSpeedViewModel voiceSpeed,
    CallPauseBaseViewModel callPauseBase,
    CallPausePerStrikeViewModel callPausePerStrike,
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

    /// <summary>The saved silence after a called combination.</summary>
    public CallPauseBaseViewModel CallPauseBase { get; } = callPauseBase;

    /// <summary>The saved extra silence every further strike of a call adds.</summary>
    public CallPausePerStrikeViewModel CallPausePerStrike { get; } = callPausePerStrike;

    [ObservableProperty]
    private string paceText = string.Empty;

    private int _pace = PurePaceLadder.NominalPercent;

    private readonly object _tempoSaveSync = new();
    private bool _updatingPace;
    private bool _updatingTempoSlider;
    private double _tempoSliderPosition = 100;
    private CancellationTokenSource? _tempoSaveCancellation;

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

    [ObservableProperty]
    private double tempoSliderMaximum = 200;

    /// <summary>The overall tempo produced by the workout pace and the four timing controls.</summary>
    public int TempoPercent => PureWorkoutTempo.CalculatePercent(_pace, CallPauseBase.BaseMilliseconds,
        CallPausePerStrike.PerStrikeMilliseconds, CommandSpacing.PauseMilliseconds, VoiceSpeed.SpeedPercent);

    /// <summary>The slowest overall tempo available through the workout pace controls with current fine-tuning.</summary>
    public int TempoSliderMinimum => PureWorkoutTempo.CalculatePercent(PaceAdjustment.MinPacePercent, CallPauseBase.BaseMilliseconds,
        CallPausePerStrike.PerStrikeMilliseconds, CommandSpacing.PauseMilliseconds, VoiceSpeed.SpeedPercent);

    private void TimingChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs args)
    {
        if (_updatingPace || args.PropertyName is not (nameof(CallPauseBaseViewModel.BaseMilliseconds)
            or nameof(CallPausePerStrikeViewModel.PerStrikeMilliseconds)
            or nameof(CommandSpacingViewModel.PauseMilliseconds)
            or nameof(VoiceSpeedViewModel.SpeedPercent)))
        {
            return;
        }

        OnPropertyChanged(nameof(TempoPercent));
        OnPropertyChanged(nameof(TempoSliderMinimum));
        PaceText = texts.Pace(TempoPercent);
        UpdateTempoSliderMaximum();
        _updatingTempoSlider = true;
        TempoSliderPosition = TempoPercent;
        _updatingTempoSlider = false;
    }

    /// <summary>Displays the workout pace beside its effect on each saved setting.</summary>
    private void SetPace(int pacePercent)
    {
        _pace = pacePercent;
        PaceText = texts.Pace(TempoPercent);
        _updatingPace = true;
        try
        {
            CallPauseBase.SetPace(pacePercent);
            CallPausePerStrike.SetPace(pacePercent);
            CommandSpacing.SetPace(pacePercent);
            VoiceSpeed.SetPace(pacePercent);
        }
        finally
        {
            _updatingPace = false;
        }

        OnPropertyChanged(nameof(TempoPercent));
        OnPropertyChanged(nameof(TempoSliderMinimum));
        UpdateTempoSliderMaximum();
        _updatingTempoSlider = true;
        TempoSliderPosition = TempoPercent;
        _updatingTempoSlider = false;
    }

    private void UpdateTempoSliderMaximum()
    {
        var maximum = PureWorkoutTempo.CalculatePercent(PureWorkoutTempo.MaximumSliderPacePercent, CallPauseBase.BaseMilliseconds,
            CallPausePerStrike.PerStrikeMilliseconds, CommandSpacing.PauseMilliseconds, VoiceSpeed.SpeedPercent);
        TempoSliderMaximum = Math.Max(maximum, TempoPercent);
    }

    /// <summary>Updates the workout pace from the overall tempo slider so speech and every pause change together.</summary>
    private void ApplyTempoSlider(double tempoPercent)
    {
        var target = Math.Clamp((int)Math.Round(tempoPercent, MidpointRounding.AwayFromZero), TempoSliderMinimum, (int)TempoSliderMaximum);
        var pace = PureWorkoutTempo.FindPacePercent(target, CallPauseBase.BaseMilliseconds, CallPausePerStrike.PerStrikeMilliseconds,
            CommandSpacing.PauseMilliseconds, VoiceSpeed.SpeedPercent);
        SetPace(pace);
        if (execution.IsRunning)
        {
            _ = execution.Handle(new PreviewWorkoutPaceCommand(pace));
        }

        HasSaveFailed = false;
        var cancellation = new CancellationTokenSource();
        lock (_tempoSaveSync)
        {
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
        await CommitTempoAsync();
    }

    private async Task SaveTempoAfterPauseAsync(CancellationTokenSource cancellation)
    {
        try
        {
            await Task.Delay(TimeSpan.FromMilliseconds(250), cancellation.Token);
            await CommitTempoAsync();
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
            var cancellation = _tempoSaveCancellation;
            _tempoSaveCancellation = null;
            cancellation?.Cancel();
        }
    }

    private async Task CommitTempoAsync()
    {
        try
        {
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
    }

    [RelayCommand]
    private async Task ResetTiming()
    {
        CallPauseBase.SliderPosition = CallPause.DefaultBaseMilliseconds;
        CallPausePerStrike.SliderPosition = CallPause.DefaultPerStrikeMilliseconds;
        CommandSpacing.SliderPosition = PureCommandSpacing.DefaultMilliseconds;
        VoiceSpeed.SliderPosition = PureVoiceSpeed.DefaultPercent;
        SetPace(PurePaceLadder.NominalPercent);
        CancelPendingTempoSave();
        try
        {
            await adaptation.Handle(new SetStartingPaceCommand(PurePaceLadder.NominalPercent));
            HasSaveFailed = false;
        }
        catch (Exception exception)
        {
            logger.Error(LogCategory, "Unable to reset the saved tempo.", exception);
            HasSaveFailed = true;
        }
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
        HasSaveFailed = false;
        HasLoadFailed = false;
        Show(style.Handle(new GetVoiceCueStyleQuery()));
        CommandSpacing.LoadCommand.Execute(null);
        VoiceSpeed.LoadCommand.Execute(null);
        CallPauseBase.LoadCommand.Execute(null);
        CallPausePerStrike.LoadCommand.Execute(null);
        if (ShowCommandSpacing)
        {
            foreach (SteppedSliderSettingViewModel slider in new SteppedSliderSettingViewModel[] { CallPauseBase, CallPausePerStrike, CommandSpacing, VoiceSpeed })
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
