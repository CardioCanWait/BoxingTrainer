using Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Customization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Ccw.Sports.BoxingTrainer.Maui.Features.Customize.ViewModels;

/// <summary>
/// View model of the timer-style picker sheet opened from the customize screen: one wheel for a number (rounds) or minutes and seconds wheels for a duration. It starts on the current value,
/// and OK completes <see cref="Result"/> with the value the wheels show (a combination outside the allowed range is first corrected on the wheels, see <see cref="PureWheelPicker"/>) while cancelling, or leaving the sheet any other way,
/// completes it with <see langword="null"/>. Closing goes through the <see cref="PopupCloser"/> the sheet attaches to.
/// </summary>
public sealed partial class ValuePickerViewModel : ObservableObject
{
    private readonly WheelPickerSpec _spec;
    private readonly PopupCloser _closer;
    private readonly TaskCompletionSource<int?> _result = new(TaskCreationOptions.RunContinuationsAsynchronously);

    [ObservableProperty]
    private int selectedPrimary;

    [ObservableProperty]
    private int selectedSecondary;

    /// <summary>Creates the picker for a title and a wheel specification, starting on <paramref name="current"/>.</summary>
    public ValuePickerViewModel(string title, WheelPickerSpec spec, int current, PopupCloser closer)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentNullException.ThrowIfNull(spec);
        ArgumentNullException.ThrowIfNull(closer);
        Title = title;
        _spec = spec;
        _closer = closer;
        var (primary, secondary) = PureWheelPicker.IndexesOf(spec, current);
        selectedPrimary = spec.Primary[primary];
        selectedSecondary = spec.IsDuration ? spec.Secondary[secondary] : 0;
    }

    /// <summary>The sheet title.</summary>
    public string Title { get; }

    /// <summary>The values of the first wheel (numbers, or minutes).</summary>
    public IReadOnlyList<int> PrimaryValues => _spec.Primary;

    /// <summary>The values of the seconds wheel; empty for a one-wheel picker.</summary>
    public IReadOnlyList<int> SecondaryValues => _spec.Secondary;

    /// <summary>Whether the seconds wheel is shown.</summary>
    public bool HasSecondary => _spec.Secondary.Count > 0;

    /// <summary>The caption above the first wheel: "min" for durations, empty for a plain number.</summary>
    public string PrimaryLabel => _spec.IsDuration ? AppResources.PickerMinutesLabel : string.Empty;

    /// <summary>The caption above the seconds wheel.</summary>
    public string SecondaryLabel => AppResources.PickerSecondsLabel;

    /// <summary>The chosen value, or <see langword="null"/> when the sheet was cancelled.</summary>
    public Task<int?> Result => _result.Task;

    /// <summary>Completes the result as cancelled without closing anything (the popup is already going away, for example after a tap outside or the back button); harmless when the picker was already answered.</summary>
    [RelayCommand]
    private void Abandon() => _result.TrySetResult(null);

    /// <summary>
    /// OK: when the two wheels show a combination the slider range does not allow (for example 0:10 or 10:50), the wheels first move to the nearest allowed value and the sheet stays open, so the confirmed
    /// value is always the one the user saw; otherwise the value is returned and the sheet closes.
    /// </summary>
    [RelayCommand]
    private Task AcceptAsync()
    {
        var value = PureWheelPicker.Compose(_spec, IndexOf(_spec.Primary, SelectedPrimary), IndexOf(_spec.Secondary, SelectedSecondary));
        var (primaryIndex, secondaryIndex) = PureWheelPicker.IndexesOf(_spec, value);
        var primary = _spec.Primary[primaryIndex];
        var secondary = _spec.IsDuration ? _spec.Secondary[secondaryIndex] : 0;
        if (primary != SelectedPrimary || secondary != SelectedSecondary)
        {
            SelectedPrimary = primary;
            SelectedSecondary = secondary;
            return Task.CompletedTask;
        }

        _result.TrySetResult(value);
        return _closer.CloseAsync();
    }

    [RelayCommand]
    private Task CancelAsync()
    {
        _result.TrySetResult(null);
        return _closer.CloseAsync();
    }

    private static int IndexOf(IReadOnlyList<int> values, int value)
    {
        for (var i = 0; i < values.Count; i++)
        {
            if (values[i] == value)
            {
                return i;
            }
        }

        return 0;
    }
}
