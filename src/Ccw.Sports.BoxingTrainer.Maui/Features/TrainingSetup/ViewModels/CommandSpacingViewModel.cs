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
public partial class CommandSpacingViewModel(CommandSpacingService spacing, IAppLogger logger) : ObservableObject
{
    private const string LogCategory = "CommandSpacing";
    private int _pauseMilliseconds = spacing.Handle(new GetCommandSpacingQuery());

    [ObservableProperty]
    private bool hasSaveFailed;

    /// <summary>The selected pause in milliseconds, snapped to the supported 50 ms increments.</summary>
    public double PauseMilliseconds
    {
        get => _pauseMilliseconds;
        set
        {
            var normalized = PureCommandSpacing.NormalizeMilliseconds((int)Math.Round(value, MidpointRounding.AwayFromZero));
            if (normalized == _pauseMilliseconds)
            {
                return;
            }

            logger.Info(LogCategory, $"UserAction: SetPauseMilliseconds {normalized}");
            HasSaveFailed = false;
            try
            {
                _pauseMilliseconds = spacing.Handle(new SaveCommandSpacingCommand(normalized));
                NotifyValueChanged();
            }
            catch (Exception exception)
            {
                logger.Error(LogCategory, "Saving the coach command spacing failed.", exception);
                HasSaveFailed = true;
                NotifyValueChanged();
            }
        }
    }

    /// <summary>Localized pause value shown beside the slider.</summary>
    public string PauseDescription => string.Format(CultureInfo.CurrentCulture, AppResources.CoachCommandPauseFormat, _pauseMilliseconds);

    /// <summary>Reloads the saved value when the settings page opens.</summary>
    [RelayCommand]
    private void Load()
    {
        HasSaveFailed = false;
        _pauseMilliseconds = spacing.Handle(new GetCommandSpacingQuery());
        NotifyValueChanged();
    }

    private void NotifyValueChanged()
    {
        OnPropertyChanged(nameof(PauseMilliseconds));
        OnPropertyChanged(nameof(PauseDescription));
    }
}
