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

/// <summary>Loads and saves the voice speed slider through <see cref="VoiceSpeedService"/> and restores the stored value if saving fails.</summary>
public partial class VoiceSpeedViewModel : ObservableObject
{
    private const string LogCategory = "VoiceSpeed";
    private readonly VoiceSpeedService _speed;
    private readonly IAppLogger _logger;
    private int _speedPercent;
    private double _sliderPosition;

    /// <summary>Loads the saved speed once and uses the same service for subsequent slider changes.</summary>
    public VoiceSpeedViewModel(VoiceSpeedService speed, IAppLogger logger)
    {
        _speed = speed;
        _logger = logger;
        _speedPercent = speed.Handle(new GetVoiceSpeedQuery());
        _sliderPosition = _speedPercent;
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

            var normalized = PureVoiceSpeed.NormalizePercent((int)Math.Round(value, MidpointRounding.AwayFromZero));
            if (normalized == _speedPercent)
            {
                return;
            }

            _logger.Info(LogCategory, $"UserAction: SetSpeedPercent {normalized}");
            HasSaveFailed = false;
            try
            {
                _speedPercent = _speed.Handle(new SaveVoiceSpeedCommand(normalized));
                NotifySelectionChanged();
            }
            catch (Exception exception)
            {
                _logger.Error(LogCategory, "Saving the coach voice speed failed.", exception);
                HasSaveFailed = true;
                _sliderPosition = _speedPercent;
                NotifyValueChanged();
            }
        }
    }

    /// <summary>The selected speed in percent of the usual speed, rounded to the supported increments.</summary>
    public int SpeedPercent => _speedPercent;

    /// <summary>Smallest supported speed.</summary>
    public int MinimumPercent => PureVoiceSpeed.MinimumPercent;

    /// <summary>Largest supported speed.</summary>
    public int MaximumPercent => PureVoiceSpeed.MaximumPercent;

    /// <summary>Localized speed value shown beside the slider.</summary>
    public string SpeedDescription => string.Format(CultureInfo.CurrentCulture, AppResources.CoachVoiceSpeedFormat, _speedPercent);

    /// <summary>Reloads the saved value when the settings page opens.</summary>
    [RelayCommand]
    private void Load()
    {
        HasSaveFailed = false;
        _speedPercent = _speed.Handle(new GetVoiceSpeedQuery());
        _sliderPosition = _speedPercent;
        NotifyValueChanged();
    }

    /// <summary>Snaps the slider thumb to the last successfully saved step.</summary>
    [RelayCommand]
    private void Snap() => SliderPosition = _speedPercent;

    private void NotifyValueChanged()
    {
        OnPropertyChanged(nameof(SpeedPercent));
        OnPropertyChanged(nameof(SpeedDescription));
        OnPropertyChanged(nameof(SliderPosition));
    }

    private void NotifySelectionChanged()
    {
        OnPropertyChanged(nameof(SpeedPercent));
        OnPropertyChanged(nameof(SpeedDescription));
    }
}
