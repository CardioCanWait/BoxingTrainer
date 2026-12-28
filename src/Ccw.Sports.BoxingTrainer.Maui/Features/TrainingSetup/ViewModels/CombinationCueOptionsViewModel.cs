using Ccw.Foundation.Logging.Abstractions;
using Ccw.Sports.BoxingTrainer.Application.Features.Audio.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Audio.Services;
using Ccw.Sports.BoxingTrainer.Domain.Audio;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Ccw.Sports.BoxingTrainer.Maui.Features.TrainingSetup.ViewModels;

/// <summary>Loads, saves and previews combination-change effects on the shared workout audio queue.</summary>
public partial class CombinationCueOptionsViewModel(CombinationCueSelectionService selection, CombinationCuePreviewService preview, IAppLogger logger) : ObservableObject
{
    /// <summary>Available effects and their selected state.</summary>
    [ObservableProperty]
    private IReadOnlyList<CombinationCueOption> options = [];

    /// <summary>Whether saving the last choice failed.</summary>
    [ObservableProperty]
    private bool hasSaveFailed;

    /// <summary>Reads the saved choice and builds the list in display order.</summary>
    [RelayCommand]
    private void Load()
    {
        var selected = selection.Selected;
        Options = [
            new(AudioEffectCue.CombinationChange, AppResources.CombinationCueShotgun, selected == AudioEffectCue.CombinationChange),
            new(AudioEffectCue.SimpleReload, AppResources.CombinationCueReload, selected == AudioEffectCue.SimpleReload),
            new(AudioEffectCue.ElectronicBeep, AppResources.CombinationCueBeepOne, selected == AudioEffectCue.ElectronicBeep),
            new(AudioEffectCue.SoftBeep, AppResources.CombinationCueBeepTwo, selected == AudioEffectCue.SoftBeep),
        ];
    }

    /// <summary>Saves the user's selected option and restores the stored choice on failure.</summary>
    [RelayCommand]
    private void Select(CombinationCueOption? option)
    {
        if (option is null || selection.Selected == option.Effect)
        {
            return;
        }
        try
        {
            selection.Handle(new SelectCombinationCueCommand(option.Effect));
            HasSaveFailed = false;
        }
        catch (Exception exception)
        {
            logger.Error("CombinationCue", "Saving the combination cue failed.", exception);
            HasSaveFailed = true;
        }
        foreach (var item in Options)
        {
            item.IsSelected = item.Effect == selection.Selected;
        }
    }

    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task PreviewAsync(CombinationCueOption? option) => option is null
        ? Task.CompletedTask
        : preview.Handle(new PreviewCombinationCueCommand(option.Effect));
}
