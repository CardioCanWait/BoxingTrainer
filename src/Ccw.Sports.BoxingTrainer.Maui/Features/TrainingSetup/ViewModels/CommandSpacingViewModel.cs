using System.Globalization;
using Ccw.Foundation.Logging.Abstractions;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services;
using Ccw.Sports.BoxingTrainer.Maui;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Ccw.Sports.BoxingTrainer.Maui.Features.TrainingSetup.ViewModels;

/// <summary>Loads and saves the command pause slider through <see cref="CommandSpacingService"/> and restores the stored value if saving fails.</summary>
public partial class CommandSpacingViewModel(CommandSpacingService spacing, IAppLogger logger) : ObservableObject
{
    private const string LogCategory = "CommandSpacing";
    private int _pauseMilliseconds = spacing.Handle(new GetCommandSpacingQuery());
    private double _sliderPosition = spacing.Handle(new GetCommandSpacingQuery());

    [ObservableProperty]
    private bool hasSaveFailed;

    /// <summary>The smooth slider position, snapped back to the saved step after dragging ends.</summary>
    public double SliderPosition
    {
        get => _sliderPosition;
        set
        {
            if (Math.Abs(value - _sliderPosition) > double.Epsilon)
            {
                _sliderPosition = value;
                OnPropertyChanged();
            }

            var normalized = PureCommandSpacing.NormalizeMilliseconds((int)Math.Round(value, MidpointRounding.AwayFromZero));
            if (normalized == _pauseMilliseconds)
            {
                return;
            }

            logger.Info(LogCategory, $"UserAction: SetPauseMilliseconds {normalized}");
            HasSaveFailed = false;
            try
            {
                _pauseMilliseconds = spacing.Handle(new SaveCommandSpacingCommand(normalized));
                NotifyValueChanged();
            }
            catch (Exception exception)
            {
                logger.Error(LogCategory, "Saving the coach command spacing failed.", exception);
                HasSaveFailed = true;
                _sliderPosition = _pauseMilliseconds;
                NotifyValueChanged();
            }
        }
    }

    /// <summary>The selected pause in milliseconds, rounded to the supported increments.</summary>
    public int PauseMilliseconds => _pauseMilliseconds;

    /// <summary>Smallest supported pause.</summary>
    public int MinimumMilliseconds => PureCommandSpacing.MinimumMilliseconds;

    /// <summary>Largest supported pause.</summary>
    public int MaximumMilliseconds => PureCommandSpacing.MaximumMilliseconds;

    /// <summary>Localized pause value shown beside the slider.</summary>
    public string PauseDescription => string.Format(CultureInfo.CurrentCulture, AppResources.CoachCommandPauseFormat, _pauseMilliseconds);

    /// <summary>Reloads the saved value when the settings page opens.</summary>
    [RelayCommand]
    private void Load()
    {
        HasSaveFailed = false;
        _pauseMilliseconds = spacing.Handle(new GetCommandSpacingQuery());
        _sliderPosition = _pauseMilliseconds;
        NotifyValueChanged();
    }

    /// <summary>Snaps the slider thumb to the last successfully saved step.</summary>
    [RelayCommand]
    private void Snap() => SliderPosition = _pauseMilliseconds;

    private void NotifyValueChanged()
    {
        OnPropertyChanged(nameof(PauseMilliseconds));
        OnPropertyChanged(nameof(PauseDescription));
        OnPropertyChanged(nameof(SliderPosition));
    }
}
