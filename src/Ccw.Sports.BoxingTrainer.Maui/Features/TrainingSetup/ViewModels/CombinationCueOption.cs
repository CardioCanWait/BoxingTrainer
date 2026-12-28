using Ccw.Sports.BoxingTrainer.Domain.Audio;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Ccw.Sports.BoxingTrainer.Maui.Features.TrainingSetup.ViewModels;

/// <summary>One effect in the settings list, with its display name and selected state.</summary>
public partial class CombinationCueOption(AudioEffectCue effect, string name, bool isSelected) : ObservableObject
{
    /// <summary>The effect played by this option.</summary>
    public AudioEffectCue Effect { get; } = effect;

    /// <summary>The localized option name.</summary>
    public string Name { get; } = name;

    /// <summary>Whether this option is saved.</summary>
    [ObservableProperty]
    private bool isSelected = isSelected;
}
