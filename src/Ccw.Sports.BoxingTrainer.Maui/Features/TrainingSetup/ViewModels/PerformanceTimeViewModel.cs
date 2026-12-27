using Ccw.Foundation.Logging.Abstractions;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services;
using Ccw.Sports.BoxingTrainer.Maui;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Execution;
using CommunityToolkit.Mvvm.Input;

namespace Ccw.Sports.BoxingTrainer.Maui.Features.TrainingSetup.ViewModels;

/// <summary>Edits the fine-tuning multiplier for the workout engine's strike-based combination performance interval.</summary>
public sealed partial class PerformanceTimeViewModel(PerformanceTimeService timing, IAppLogger logger) : SteppedSliderSettingViewModel(
    () => timing.Handle(new GetPerformanceTimeMultiplierQuery()),
    PerformanceTimeMultiplier.NormalizePercent,
    percent => timing.Handle(new SavePerformanceTimeMultiplierCommand(percent)),
    logger,
    "CombinationTiming",
    "SetPerformanceTimeMultiplier",
    "Saving combination performance time failed.",
    (value, pace) => (int)Math.Round(value * 100d / pace, MidpointRounding.AwayFromZero),
    (value, pace, _) => (int)Math.Round(value * pace / 100d, MidpointRounding.AwayFromZero),
    PerformanceTimeMultiplier.MinimumPercent,
    PerformanceTimeMultiplier.MaximumPercent)
{
    /// <summary>The selected performance-time multiplier in percent.</summary>
    public int MultiplierPercent => Value;

    /// <summary>Smallest supported performance-time multiplier.</summary>
    public int MinimumPercent => MinimumEffectivePercent;

    /// <summary>Largest supported performance-time multiplier.</summary>
    public int MaximumPercent => MaximumEffectivePercent;

    /// <summary>The multiplier shown beside the slider.</summary>
    public string MultiplierDescription => Preview(AppResources.CoachVoiceSpeedFormat, NormalizedEffectiveSliderPosition);

    /// <summary>Reloads the saved value when Settings opens.</summary>
    [RelayCommand]
    private void Load() => Reload();

    /// <summary>Snaps the slider thumb to the last successfully saved step.</summary>
    [RelayCommand]
    private void Snap() => SnapToSaved();

    /// <inheritdoc />
    protected override void NotifyValueProperties()
    {
        OnPropertyChanged(nameof(MultiplierPercent));
        OnPropertyChanged(nameof(MultiplierDescription));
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
