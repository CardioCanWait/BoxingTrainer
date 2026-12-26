using Ccw.Foundation.Logging.Abstractions;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services;
using Ccw.Sports.BoxingTrainer.Maui;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Execution;
using CommunityToolkit.Mvvm.Input;

namespace Ccw.Sports.BoxingTrainer.Maui.Features.TrainingSetup.ViewModels;

/// <summary>Loads and saves the slider of the extra silence every further strike adds through <see cref="CallPauseService"/> (stepped-slider behavior from <see cref="SteppedSliderSettingViewModel"/>) and restores the stored value if saving fails.</summary>
public sealed partial class CallPausePerStrikeViewModel(CallPauseService pause, IAppLogger logger) : SteppedSliderSettingViewModel(
    () => pause.Handle(new GetCallPauseQuery()).PerExtraStrikeMilliseconds,
    CallPause.NormalizePerStrikeMilliseconds,
    milliseconds => pause.Handle(new SaveCallPausePerStrikeCommand(milliseconds)),
    logger,
    "CallPause",
    "SetCallPausePerStrike",
    "Saving the coach extra pause per strike failed.")
{
    /// <summary>The selected pause in milliseconds, rounded to the supported increments.</summary>
    public int PerStrikeMilliseconds => Value;

    /// <summary>Smallest supported pause.</summary>
    public int MinimumMilliseconds => CallPause.MinimumPerStrikeMilliseconds;

    /// <summary>Largest supported pause.</summary>
    public int MaximumMilliseconds => CallPause.MaximumPerStrikeMilliseconds;

    /// <summary>Localized pause value shown beside the slider.</summary>
    public string PauseDescription => Preview(AppResources.CoachCommandPauseFormat, Math.Min(CallPause.Longest.TotalMilliseconds, PurePaceLadder.PauseMilliseconds(Value, PacePercent)));

    /// <summary>Reloads the saved value when the settings page opens.</summary>
    [RelayCommand]
    private void Load() => Reload();

    /// <summary>Snaps the slider thumb to the last successfully saved step.</summary>
    [RelayCommand]
    private void Snap() => SnapToSaved();

    /// <inheritdoc />
    protected override void NotifyValueProperties()
    {
        OnPropertyChanged(nameof(PerStrikeMilliseconds));
        OnPropertyChanged(nameof(PauseDescription));
    }
}
