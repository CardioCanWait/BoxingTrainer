using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Ccw.Sports.BoxingTrainer.Maui.Features.TrainingSetup.ViewModels;

/// <summary>View model of the training settings page: the sport choice and the coach choices, loaded together when the page opens.</summary>
public partial class TrainingSettingsViewModel(SportChoiceViewModel sports, CoachSetupViewModel coach) : ObservableObject
{
    /// <summary>The combat sports choice.</summary>
    public SportChoiceViewModel Sports { get; } = sports;

    /// <summary>The coach choices.</summary>
    public CoachSetupViewModel Coach { get; } = coach;

    [RelayCommand]
    private Task LoadAsync() => Task.WhenAll(Sports.LoadCommand.ExecuteAsync(null), Coach.LoadCommand.ExecuteAsync(null));
}
