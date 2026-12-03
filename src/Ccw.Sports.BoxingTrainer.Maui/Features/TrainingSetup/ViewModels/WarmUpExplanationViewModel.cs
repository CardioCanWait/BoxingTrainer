using Ccw.Foundation.Logging.Abstractions;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Ccw.Sports.BoxingTrainer.Maui.Features.TrainingSetup.ViewModels;

/// <summary>
/// The switch of the training settings page for the warm-up explanation. A change is saved at once through <see cref="WarmUpExplanationService"/>; when it
/// cannot be saved the stored value is shown again with an error.
/// </summary>
public partial class WarmUpExplanationViewModel(WarmUpExplanationService explanation, IAppLogger logger) : ObservableObject
{
    private const string LogCategory = "WarmUpExplanation";

    private bool _isOn = explanation.Handle(new GetWarmUpExplanationQuery());

    [ObservableProperty]
    private bool hasSaveFailed;

    /// <summary>Whether the coach explains how the workout works during the warm-up.</summary>
    public bool IsOn
    {
        get => _isOn;
        set => Choose(value);
    }

    /// <summary>Shows the stored value again.</summary>
    [RelayCommand]
    private void Load()
    {
        HasSaveFailed = false;
        Show(explanation.Handle(new GetWarmUpExplanationQuery()));
    }

    private void Choose(bool isOn)
    {
        if (isOn == _isOn)
        {
            return;
        }

        logger.Info(LogCategory, $"UserAction: ExplainWarmUp {isOn}");
        HasSaveFailed = false;
        try
        {
            Show(explanation.Handle(new SaveWarmUpExplanationCommand(isOn)));
        }
        catch (Exception exception)
        {
            logger.Error(LogCategory, "Saving the warm-up explanation choice failed.", exception);
            HasSaveFailed = true;
            Show(_isOn);
        }
    }

    private void Show(bool isOn)
    {
        _isOn = isOn;
        OnPropertyChanged(nameof(IsOn));
    }
}
