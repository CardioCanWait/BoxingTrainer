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
public partial class CommandSpacingViewModel : ObservableObject
{
    private const string LogCategory = "CommandSpacing";
    private readonly CommandSpacingService _spacing;
    private readonly IAppLogger _logger;
    private int _pauseMilliseconds;
    private double _sliderPosition;

    /// <summary>Loads the saved pause once and uses the same service for subsequent slider changes.</summary>
    public CommandSpacingViewModel(CommandSpacingService spacing, IAppLogger logger)
    {
        _spacing = spacing;
        _logger = logger;
        _pauseMilliseconds = spacing.Handle(new GetCommandSpacingQuery());
        _sliderPosition = _pauseMilliseconds;
    }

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

            _logger.Info(LogCategory, $"UserAction: SetPauseMilliseconds {normalized}");
            HasSaveFailed = false;
            try
            {
                _pauseMilliseconds = _spacing.Handle(new SaveCommandSpacingCommand(normalized));
                NotifySelectionChanged();
            }
            catch (Exception exception)
            {
                _logger.Error(LogCategory, "Saving the coach command spacing failed.", exception);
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
        _pauseMilliseconds = _spacing.Handle(new GetCommandSpacingQuery());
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

    private void NotifySelectionChanged()
    {
        OnPropertyChanged(nameof(PauseMilliseconds));
        OnPropertyChanged(nameof(PauseDescription));
    }
}
