using Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Ccw.Sports.BoxingTrainer.Maui.Features.TrainingSetup.ViewModels;

/// <summary>
/// View model of the punch guide pop-up: the six numbered punches (number, name, description and photo) so users know what each number means. The pop-up also
/// shows the hint that, unless said otherwise, a move is done on the side opposite to the previous one. It closes through its <see cref="PopupCloser"/>.
/// </summary>
public partial class PunchGuideViewModel(PopupCloser closer) : ObservableObject
{
    /// <summary>The six standard punches in number order, each shown as a card with its photo.</summary>
    public IReadOnlyList<PunchGuideItem> PunchGuide { get; } =
    [
        new("1", AppResources.PunchJabName, AppResources.PunchJabDescription, "punch_1_jab.png"),
        new("2", AppResources.PunchCrossName, AppResources.PunchCrossDescription, "punch_2_cross.png"),
        new("3", AppResources.PunchLeadHookName, AppResources.PunchLeadHookDescription, "punch_3_lead_hook.png"),
        new("4", AppResources.PunchRearHookName, AppResources.PunchRearHookDescription, "punch_4_rear_hook.png"),
        new("5", AppResources.PunchLeadUppercutName, AppResources.PunchLeadUppercutDescription, "punch_5_lead_uppercut.png"),
        new("6", AppResources.PunchRearUppercutName, AppResources.PunchRearUppercutDescription, "punch_6_rear_uppercut.png"),
    ];

    [RelayCommand]
    private Task CloseAsync() => closer.CloseAsync();
}
