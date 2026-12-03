using Ccw.Foundation.Logging.Abstractions;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services;
using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Ccw.Sports.BoxingTrainer.Maui.Features.TrainingSetup.ViewModels;

/// <summary>
/// The choice of the fighting stance, shared by the setup tour and the training settings page. A pick is saved at once through
/// <see cref="FighterStanceService"/>; when it cannot be saved the stored stance is shown again with an error. A user who never picked has the
/// orthodox stance.
/// </summary>
public partial class StanceChoiceViewModel(FighterStanceService stances, IAppLogger logger) : ObservableObject
{
    private const string LogCategory = "StanceChoice";

    private FighterStance _stance = stances.Handle(new GetFighterStanceQuery());

    [ObservableProperty]
    private bool hasSaveFailed;

    /// <summary>Whether the orthodox stance is chosen; setting it to <see langword="true"/> chooses it.</summary>
    public bool IsOrthodox
    {
        get => _stance == FighterStance.Orthodox;
        set
        {
            if (value)
            {
                Choose(FighterStance.Orthodox);
            }
        }
    }

    /// <summary>Whether the southpaw stance is chosen; setting it to <see langword="true"/> chooses it.</summary>
    public bool IsSouthpaw
    {
        get => _stance == FighterStance.Southpaw;
        set
        {
            if (value)
            {
                Choose(FighterStance.Southpaw);
            }
        }
    }

    /// <summary>Shows the stored stance again.</summary>
    [RelayCommand]
    private void Load()
    {
        HasSaveFailed = false;
        Show(stances.Handle(new GetFighterStanceQuery()));
    }

    private void Choose(FighterStance stance)
    {
        if (stance == _stance)
        {
            return;
        }

        logger.Info(LogCategory, $"UserAction: ChooseStance {stance}");
        HasSaveFailed = false;
        try
        {
            Show(stances.Handle(new SaveFighterStanceCommand(stance)));
        }
        catch (Exception exception)
        {
            logger.Error(LogCategory, "Saving the stance failed.", exception);
            HasSaveFailed = true;
            Show(_stance);
        }
    }

    private void Show(FighterStance stance)
    {
        _stance = stance;
        OnPropertyChanged(nameof(IsOrthodox));
        OnPropertyChanged(nameof(IsSouthpaw));
    }
}
