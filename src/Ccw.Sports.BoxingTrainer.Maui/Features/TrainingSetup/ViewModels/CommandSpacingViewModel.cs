using Ccw.Sports.BoxingTrainer.Primitives.Features.Execution;
using Ccw.Foundation.Logging.Abstractions;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services;
using Ccw.Sports.BoxingTrainer.Maui;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;
using CommunityToolkit.Mvvm.Input;

namespace Ccw.Sports.BoxingTrainer.Maui.Features.TrainingSetup.ViewModels;

/// <summary>Loads and saves the command pause slider through <see cref="CommandSpacingService"/> (stepped-slider behavior from <see cref="SteppedSliderSettingViewModel"/>) and restores the stored value if saving fails.</summary>
public sealed partial class CommandSpacingViewModel(CommandSpacingService spacing, IAppLogger logger) : SteppedSliderSettingViewModel(
    () => spacing.Handle(new GetCommandSpacingQuery()),
    PureCommandSpacing.NormalizeMilliseconds,
    milliseconds => spacing.Handle(new SaveCommandSpacingCommand(milliseconds)),
    logger,
    "CommandSpacing",
    "SetPauseMilliseconds",
    "Saving the coach command spacing failed.",
    (value, pace) => (int)Math.Round(value * 100d / pace, MidpointRounding.AwayFromZero),
    (value, pace, _) => (int)Math.Round(value * pace / 100d, MidpointRounding.AwayFromZero),
    PureCommandSpacing.MinimumMilliseconds,
    PureCommandSpacing.MaximumMilliseconds)
{
    /// <summary>The selected pause in milliseconds, rounded to the supported increments.</summary>
    public int PauseMilliseconds => Value;

    /// <summary>Smallest supported pause.</summary>
    public int MinimumMilliseconds => MinimumEffectivePercent;

    /// <summary>Largest supported pause.</summary>
    public int MaximumMilliseconds => MaximumEffectivePercent;

    /// <summary>Localized pause value shown beside the slider.</summary>
    public string PauseDescription => Preview(AppResources.CoachCommandPauseFormat, PurePaceLadder.PauseMilliseconds(Value, PacePercent));

    /// <summary>Reloads the saved value when the settings page opens.</summary>
    [RelayCommand]
    private void Load() => Reload();

    /// <summary>Snaps the slider thumb to the last successfully saved step.</summary>
    [RelayCommand]
    private void Snap() => SnapToSaved();

    /// <inheritdoc />
    protected override void NotifyValueProperties()
    {
        OnPropertyChanged(nameof(PauseMilliseconds));
        OnPropertyChanged(nameof(PauseDescription));
    }

    /// <inheritdoc />
    protected override void NotifyRangeProperties(bool minimumFirst)
    {
        if (minimumFirst)
        {
            OnPropertyChanged(nameof(MinimumMilliseconds));
            OnPropertyChanged(nameof(MaximumMilliseconds));
            return;
        }

        OnPropertyChanged(nameof(MaximumMilliseconds));
        OnPropertyChanged(nameof(MinimumMilliseconds));
    }
}
