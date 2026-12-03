using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Ccw.Sports.BoxingTrainer.Maui.Features.TrainingSetup.ViewModels;

/// <summary>View model of the training settings page: the sport choice, the stance choice, the coach choices and the warm-up explanation switch, loaded together when the page opens.</summary>
public partial class TrainingSettingsViewModel(SportChoiceViewModel sports, StanceChoiceViewModel stance, CoachSetupViewModel coach, WarmUpExplanationViewModel warmUpExplanation)
    : ObservableObject
{
    /// <summary>The combat sports choice.</summary>
    public SportChoiceViewModel Sports { get; } = sports;

    /// <summary>The stance choice.</summary>
    public StanceChoiceViewModel Stance { get; } = stance;

    /// <summary>The coach choices.</summary>
    public CoachSetupViewModel Coach { get; } = coach;

    /// <summary>The warm-up explanation switch.</summary>
    public WarmUpExplanationViewModel WarmUpExplanation { get; } = warmUpExplanation;

    [RelayCommand]
    private Task LoadAsync()
    {
        Stance.LoadCommand.Execute(null);
        WarmUpExplanation.LoadCommand.Execute(null);
        return Task.WhenAll(Sports.LoadCommand.ExecuteAsync(null), Coach.LoadCommand.ExecuteAsync(null));
    }
}
