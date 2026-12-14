using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Ccw.Sports.BoxingTrainer.Maui.Features.TrainingSetup.ViewModels;

/// <summary>View model of Training Settings: loads sports, stance, coach voice and pause controls, and the workout explanation switch when the page opens.</summary>
public partial class TrainingSettingsViewModel : ObservableObject
{
    public TrainingSettingsViewModel(SportChoiceViewModel sports, StanceChoiceViewModel stance, CoachSetupViewModel coach, WarmUpExplanationViewModel warmUpExplanation)
    {
        Sports = sports;
        Stance = stance;
        Coach = coach;
        Coach.ShowCommandSpacing = true;
        WarmUpExplanation = warmUpExplanation;
    }

    /// <summary>The combat sports choice.</summary>
    public SportChoiceViewModel Sports { get; }

    /// <summary>The stance choice.</summary>
    public StanceChoiceViewModel Stance { get; }

    /// <summary>The coach choices.</summary>
    public CoachSetupViewModel Coach { get; }

    /// <summary>The warm-up explanation switch.</summary>
    public WarmUpExplanationViewModel WarmUpExplanation { get; }

    [RelayCommand]
    private Task LoadAsync()
    {
        Stance.LoadCommand.Execute(null);
        WarmUpExplanation.LoadCommand.Execute(null);
        return Task.WhenAll(Sports.LoadCommand.ExecuteAsync(null), Coach.LoadCommand.ExecuteAsync(null));
    }
}
