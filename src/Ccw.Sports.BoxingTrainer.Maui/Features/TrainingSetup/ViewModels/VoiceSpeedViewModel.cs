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
    "Saving the coach voice speed failed.",
    ToEffectivePercent,
    FromEffectivePercent,
    PureVoiceSpeed.MinimumPercent,
    PureVoiceSpeed.MaximumPercent)
{
    /// <summary>The selected speed in percent of the usual speed, rounded to the supported increments.</summary>
    public int SpeedPercent => Value;

    /// <summary>Smallest supported speed.</summary>
    public int MinimumPercent => MinimumEffectivePercent;

    /// <summary>Largest supported speed.</summary>
    public int MaximumPercent => MaximumEffectivePercent;

    /// <summary>Localized speed value shown beside the slider.</summary>
    public string SpeedDescription => Preview(AppResources.CoachVoiceSpeedFormat, NormalizedEffectiveSliderPosition);

    private static int ToEffectivePercent(int value, int pace) =>
        (int)Math.Round(PureSpeechSpeed.Commands(pace, value) / PureSpeechSpeed.AtNormalPace * 100, MidpointRounding.AwayFromZero);

    private static int FromEffectivePercent(int value, int pace, int current)
    {
        if (ToEffectivePercent(current, pace) == value)
        {
            return current;
        }

        return Enumerable.Range(
            0,
            ((PureVoiceSpeed.MaximumPercent - PureVoiceSpeed.MinimumPercent) / PureVoiceSpeed.StepPercent) + 1)
        .Select(index => PureVoiceSpeed.MinimumPercent + (index * PureVoiceSpeed.StepPercent))
        .MinBy(candidate => Math.Abs(ToEffectivePercent(candidate, pace) - value));
    }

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

    /// <inheritdoc />
    protected override void NotifyRangeProperties(bool minimumFirst)
    {
        if (minimumFirst)
        {
            OnPropertyChanged(nameof(MinimumPercent));
            OnPropertyChanged(nameof(MaximumPercent));
            return;
        }

        OnPropertyChanged(nameof(MaximumPercent));
        OnPropertyChanged(nameof(MinimumPercent));
    }
}
