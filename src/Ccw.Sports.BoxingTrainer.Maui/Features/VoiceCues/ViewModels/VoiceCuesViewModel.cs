using Ccw.Sports.BoxingTrainer.Application.Features.Audio.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Audio.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Audio.Services;
using Ccw.Sports.BoxingTrainer.Domain.Audio;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Ccw.Sports.BoxingTrainer.Maui.Features.VoiceCues.ViewModels;

/// <summary>
/// Owns the voice cues page: the choice between hearing techniques by name or by the standard punch numbers. It loads and saves
/// through <see cref="VoiceCueStyleService"/>; the choice is stored the moment it changes and applies from the next workout.
/// The page also shows the localized hint that, unless said otherwise, a move is done on the side opposite to the previous one,
/// and a guide of the six numbered punches (number, name, description and photo) so users know what each number means.
/// </summary>
public partial class VoiceCuesViewModel : ObservableObject
{
    private readonly VoiceCueStyleService _style;
    private bool _loading;

    /// <summary>Creates the view model and shows the saved style.</summary>
    public VoiceCuesViewModel(VoiceCueStyleService style)
    {
        _style = style;
        _loading = true;
        IsNumbers = style.Handle(new GetVoiceCueStyleQuery()) == TechniqueCueStyle.Numbers;
        _loading = false;
    }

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

    /// <summary>True when the coach calls the six standard punches by number; false when every technique is called by name.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsNames))]
    private bool isNumbers;

    /// <summary>True when techniques are called by name; the opposite of <see cref="IsNumbers"/>.</summary>
    public bool IsNames => !IsNumbers;

    /// <summary>Chooses names; stored immediately.</summary>
    [RelayCommand]
    private void SelectNames() => IsNumbers = false;

    /// <summary>Chooses the standard punch numbers; stored immediately.</summary>
    [RelayCommand]
    private void SelectNumbers() => IsNumbers = true;

    partial void OnIsNumbersChanged(bool value)
    {
        if (!_loading)
        {
            _style.Handle(new SaveVoiceCueStyleCommand(value ? TechniqueCueStyle.Numbers : TechniqueCueStyle.Names));
        }
    }
}
