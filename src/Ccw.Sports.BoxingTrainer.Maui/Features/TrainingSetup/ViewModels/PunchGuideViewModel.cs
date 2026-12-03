using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Ccw.Sports.BoxingTrainer.Maui.Features.TrainingSetup.ViewModels;

/// <summary>
/// View model of the punch guide pop-up: the six numbered punches (number, name, description and photo) so users know what each number means. Names come
/// from <see cref="WorkoutTexts"/> and, like the descriptions, the photos and the hint, say left and right according to the user's stance. The hint says
/// that, unless said otherwise, a move is done on the side opposite to the previous one. The pop-up closes through its <see cref="PopupCloser"/>.
/// </summary>
public partial class PunchGuideViewModel : ObservableObject
{
    private readonly PopupCloser _closer;

    /// <summary>Builds the cards for the stance saved at the moment the pop-up opens.</summary>
    public PunchGuideViewModel(PopupCloser closer, WorkoutTexts texts)
    {
        ArgumentNullException.ThrowIfNull(texts);
        _closer = closer;
        var southpaw = texts.Stance == FighterStance.Southpaw;
        SideHint = southpaw ? AppResources.VoiceCuesSideHintSouthpaw : AppResources.VoiceCuesSideHint;
        PunchGuide =
        [
            Item("1", "jab", southpaw ? AppResources.PunchJabRightDescription : AppResources.PunchJabLeftDescription, "punch_1_jab.png"),
            Item("2", "cross", southpaw ? AppResources.PunchCrossLeftDescription : AppResources.PunchCrossRightDescription, "punch_2_cross.png"),
            Item("3", "lead-hook", southpaw ? AppResources.PunchHookRightDescription : AppResources.PunchHookLeftDescription, "punch_3_lead_hook.png"),
            Item("4", "rear-hook", southpaw ? AppResources.PunchHookLeftDescription : AppResources.PunchHookRightDescription, "punch_4_rear_hook.png"),
            Item("5", "lead-uppercut", southpaw ? AppResources.PunchUppercutRightDescription : AppResources.PunchUppercutLeftDescription, "punch_5_lead_uppercut.png"),
            Item("6", "rear-uppercut", southpaw ? AppResources.PunchUppercutLeftDescription : AppResources.PunchUppercutRightDescription, "punch_6_rear_uppercut.png"),
        ];

        PunchGuideItem Item(string number, string techniqueId, string description, string image) =>
            new(number, texts.TechniqueName(techniqueId), description, image, southpaw);
    }

    /// <summary>The six standard punches in number order, each shown as a card with its photo.</summary>
    public IReadOnlyList<PunchGuideItem> PunchGuide { get; }

    /// <summary>The note under the cards about which side a move is done on.</summary>
    public string SideHint { get; }

    [RelayCommand]
    private Task CloseAsync() => _closer.CloseAsync();
}
