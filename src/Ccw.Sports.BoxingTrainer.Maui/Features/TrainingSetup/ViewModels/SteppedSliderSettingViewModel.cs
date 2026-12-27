using Ccw.Foundation.Logging.Abstractions;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Execution;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Ccw.Sports.BoxingTrainer.Maui.Features.TrainingSetup.ViewModels;

/// <summary>
/// Shared behavior of a saved whole-number setting edited with a stepped slider: the smooth thumb position, snapping to the nearest supported step through the supplied normalizer,
/// saving through the supplied delegate and restoring the stored value when saving fails. Concrete settings (<see cref="CommandSpacingViewModel"/>, <see cref="VoiceSpeedViewModel"/>)
/// supply the application service delegates and expose the value and its description under their own binding names, raised from <see cref="NotifyValueProperties"/>, and declare the <c>[RelayCommand]</c> methods that call <see cref="Reload"/> and <see cref="SnapToSaved"/>.
/// </summary>
public abstract partial class SteppedSliderSettingViewModel : ObservableObject
{
    private readonly Func<int> _load;
    private readonly Func<int, int> _normalize;
    private readonly Func<int, int> _save;
    private readonly IAppLogger _logger;
    private readonly string _logCategory;
    private readonly string _logAction;
    private readonly string _saveFailureMessage;
    private readonly Func<int, int, int> _toEffectiveValue;
    private readonly Func<int, int, int, int> _toSavedValue;
    private readonly int _minimumSavedValue;
    private readonly int _maximumSavedValue;
    private int _value;
    private double _sliderPosition;
    private bool _updatingFromPace;

    /// <summary>Loads the saved value once; later slider changes use the same delegates.</summary>
    /// <param name="load">Reads the saved value.</param>
    /// <param name="normalize">Snaps a raw value to the nearest supported step inside the range.</param>
    /// <param name="save">Stores a normalized value and returns what was stored.</param>
    /// <param name="logger">Receives user-action and failure log entries.</param>
    /// <param name="logCategory">Log category of the setting.</param>
    /// <param name="logAction">Name of the user action logged with the new value.</param>
    /// <param name="saveFailureMessage">Message logged when saving fails.</param>
    protected SteppedSliderSettingViewModel(Func<int> load, Func<int, int> normalize, Func<int, int> save, IAppLogger logger,
        string logCategory, string logAction, string saveFailureMessage, Func<int, int, int>? toEffectiveValue = null,
        Func<int, int, int, int>? toSavedValue = null, int minimumSavedValue = 0, int maximumSavedValue = int.MaxValue)
    {
        _load = load;
        _normalize = normalize;
        _save = save;
        _logger = logger;
        _logCategory = logCategory;
        _logAction = logAction;
        _saveFailureMessage = saveFailureMessage;
        _toEffectiveValue = toEffectiveValue ?? ((value, _) => value);
        _toSavedValue = toSavedValue ?? ((value, _, _) => value);
        _minimumSavedValue = minimumSavedValue;
        _maximumSavedValue = maximumSavedValue;
        _value = load();
        _sliderPosition = _toEffectiveValue(_value, PacePercent);
    }

    [ObservableProperty]
    private bool hasSaveFailed;

    /// <summary>The smooth slider position, snapped back to the saved step after dragging ends.</summary>
    public double SliderPosition
    {
        get => _sliderPosition;
        set
        {
            if (_updatingFromPace)
            {
                // MAUI can write back a value coerced against the old thumb position while a pace update changes
                // the slider bounds. SetPace publishes the correct effective thumb after both bounds are applied.
                return;
            }

            if (Math.Abs(value - _sliderPosition) > double.Epsilon)
            {
                _sliderPosition = value;
                OnPropertyChanged();
            }

            var effective = (int)Math.Round(value, MidpointRounding.AwayFromZero);
            var normalized = _normalize(_toSavedValue(effective, PacePercent, _value));
            if (normalized == _value)
            {
                return;
            }

            _logger.Info(_logCategory, $"UserAction: {_logAction} {normalized}");
            HasSaveFailed = false;
            try
            {
                _value = _save(normalized);
                NotifyValueProperties();
            }
            catch (Exception exception)
            {
                _logger.Error(_logCategory, _saveFailureMessage, exception);
                HasSaveFailed = true;
                _sliderPosition = _toEffectiveValue(_value, PacePercent);
                NotifyValueProperties();
                OnPropertyChanged(nameof(SliderPosition));
            }
        }
    }

    /// <summary>The workout pace used for the preview.</summary>
    protected int PacePercent { get; private set; } = PurePaceLadder.NominalPercent;

    /// <summary>Refreshes the playback preview without changing the saved slider position.</summary>
    internal void SetPace(int pacePercent)
    {
        if (PacePercent == pacePercent)
        {
            return;
        }

        var oldMinimum = MinimumEffectivePercent;
        var oldMaximum = MaximumEffectivePercent;
        PacePercent = pacePercent;
        _updatingFromPace = true;
        try
        {
            var newMinimum = MinimumEffectivePercent;
            var newMaximum = MaximumEffectivePercent;
            // Keep the bound pair valid even when consecutive pace values produce disjoint ranges.
            var minimumFirst = newMaximum < oldMinimum || newMinimum < oldMinimum;
            NotifyRangeProperties(minimumFirst);
            _sliderPosition = _toEffectiveValue(_value, PacePercent);
            NotifyValueProperties();
            OnPropertyChanged(nameof(SliderPosition));
        }
        finally
        {
            _updatingFromPace = false;
        }
    }

    protected string Preview(string format, double effective)
    {
        var culture = System.Globalization.CultureInfo.CurrentCulture;
        return string.Format(culture, format, Math.Round(effective, MidpointRounding.AwayFromZero));
    }

    /// <summary>The saved value, rounded to the supported steps.</summary>
    protected int Value => _value;

    /// <summary>The effective slider value represented by the nearest saved step at the current pace.</summary>
    protected double NormalizedEffectiveSliderPosition
    {
        get
        {
            var requested = (int)Math.Round(_sliderPosition, MidpointRounding.AwayFromZero);
            var saved = _normalize(_toSavedValue(requested, PacePercent, _value));
            return _toEffectiveValue(saved, PacePercent);
        }
    }

    /// <summary>Minimum and maximum effective values corresponding to the saved setting's supported bounds.</summary>
    protected int MinimumEffectivePercent => _toEffectiveValue(_minimumSavedValue, PacePercent);
    protected int MaximumEffectivePercent => _toEffectiveValue(_maximumSavedValue, PacePercent);

    /// <summary>Raises change notifications for the value and description properties the concrete setting exposes.</summary>
    protected abstract void NotifyValueProperties();

    /// <summary>Notifies pace-dependent bounds in an order that keeps the bound pair valid in a bound slider.</summary>
    protected abstract void NotifyRangeProperties(bool minimumFirst);

    /// <summary>Reloads the saved value; the concrete view model exposes it as its <c>LoadCommand</c> for the settings page that opens.</summary>
    protected void Reload()
    {
        HasSaveFailed = false;
        _value = _load();
        _sliderPosition = _toEffectiveValue(_value, PacePercent);
        NotifyValueProperties();
        OnPropertyChanged(nameof(SliderPosition));
    }

    /// <summary>Snaps the slider thumb to the last successfully saved step; the concrete view model exposes it as its <c>SnapCommand</c>.</summary>
    protected void SnapToSaved() => SliderPosition = _toEffectiveValue(_value, PacePercent);
}
