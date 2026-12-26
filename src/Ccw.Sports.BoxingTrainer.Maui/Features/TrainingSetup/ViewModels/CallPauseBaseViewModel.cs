using Ccw.Foundation.Logging.Abstractions;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services;
using Ccw.Sports.BoxingTrainer.Maui;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Execution;
using CommunityToolkit.Mvvm.Input;

namespace Ccw.Sports.BoxingTrainer.Maui.Features.TrainingSetup.ViewModels;

/// <summary>Loads and saves the slider of the silence after a called combination through <see cref="CallPauseService"/> (stepped-slider behavior from <see cref="SteppedSliderSettingViewModel"/>) and restores the stored value if saving fails.</summary>
public sealed partial class CallPauseBaseViewModel(CallPauseService pause, IAppLogger logger) : SteppedSliderSettingViewModel(
    () => pause.Handle(new GetCallPauseQuery()).BaseMilliseconds,
    CallPause.NormalizeBaseMilliseconds,
    milliseconds => pause.Handle(new SaveCallPauseBaseCommand(milliseconds)),
    logger,
    "CallPause",
    "SetCallPauseBase",
    "Saving the coach base pause failed.")
{
    /// <summary>The selected pause in milliseconds, rounded to the supported increments.</summary>
    public int BaseMilliseconds => Value;

    /// <summary>Smallest supported pause.</summary>
    public int MinimumMilliseconds => CallPause.MinimumBaseMilliseconds;

    /// <summary>Largest supported pause.</summary>
    public int MaximumMilliseconds => CallPause.MaximumBaseMilliseconds;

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
        OnPropertyChanged(nameof(BaseMilliseconds));
        OnPropertyChanged(nameof(PauseDescription));
    }
}
