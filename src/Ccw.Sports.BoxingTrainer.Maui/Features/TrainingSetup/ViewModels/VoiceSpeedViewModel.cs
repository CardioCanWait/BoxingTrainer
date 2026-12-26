using Ccw.Sports.BoxingTrainer.Primitives.Features.Execution;
using Ccw.Foundation.Logging.Abstractions;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services;
using Ccw.Sports.BoxingTrainer.Maui;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;
using CommunityToolkit.Mvvm.Input;

namespace Ccw.Sports.BoxingTrainer.Maui.Features.TrainingSetup.ViewModels;

/// <summary>Loads and saves the voice speed slider through <see cref="VoiceSpeedService"/> (stepped-slider behavior from <see cref="SteppedSliderSettingViewModel"/>) and restores the stored value if saving fails.</summary>
public sealed partial class VoiceSpeedViewModel(VoiceSpeedService speed, IAppLogger logger) : SteppedSliderSettingViewModel(
    () => speed.Handle(new GetVoiceSpeedQuery()),
    PureVoiceSpeed.NormalizePercent,
    percent => speed.Handle(new SaveVoiceSpeedCommand(percent)),
    logger,
    "VoiceSpeed",
    "SetSpeedPercent",
    "Saving the coach voice speed failed.")
{
    /// <summary>The selected speed in percent of the usual speed, rounded to the supported increments.</summary>
    public int SpeedPercent => Value;

    /// <summary>Smallest supported speed.</summary>
    public int MinimumPercent => PureVoiceSpeed.MinimumPercent;

    /// <summary>Largest supported speed.</summary>
    public int MaximumPercent => PureVoiceSpeed.MaximumPercent;

    /// <summary>Localized speed value shown beside the slider.</summary>
    public string SpeedDescription => Preview(AppResources.CoachVoiceSpeedFormat, Math.Round(PureSpeechSpeed.Commands(PacePercent, Value) / PureSpeechSpeed.AtNormalPace * 100, 1));

    /// <summary>Reloads the saved value when the settings page opens.</summary>
    [RelayCommand]
    private void Load() => Reload();

    /// <summary>Snaps the slider thumb to the last successfully saved step.</summary>
    [RelayCommand]
    private void Snap() => SnapToSaved();

    /// <inheritdoc />
    protected override void NotifyValueProperties()
    {
        OnPropertyChanged(nameof(SpeedPercent));
        OnPropertyChanged(nameof(SpeedDescription));
    }
}
