using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;

/// <summary>
/// A combat sport offered as a choice on a screen: the sport, its localized name and whether it is selected. Built by <see cref="WorkoutTexts"/>; the selection
/// is bound two-way to the control that shows it, and the screen's view model reads it.
/// </summary>
public partial class SportOption(CombatSport sport, string name, bool isSelected) : ObservableObject
{
    /// <summary>The sport.</summary>
    public CombatSport Sport { get; } = sport;

    /// <summary>The localized sport name.</summary>
    public string Name { get; } = name;

    /// <summary>Whether the sport is selected.</summary>
    [ObservableProperty]
    private bool isSelected = isSelected;
}
