using CommunityToolkit.Mvvm.ComponentModel;

namespace Ccw.Sports.BoxingTrainer.Maui.Features.TrainingSetup.ViewModels;

/// <summary>
/// A coach voice offered as a choice: its stored id, the speaker name shown as it is in every language, and whether it is the voice in use. Built by
/// <see cref="CoachSetupViewModel"/>; the selection is bound two-way to the control that shows it.
/// </summary>
public partial class VoiceOption(string voiceId, string name, bool isSelected) : ObservableObject
{
    /// <summary>Stable id of the voice.</summary>
    public string VoiceId { get; } = voiceId;

    /// <summary>The speaker name.</summary>
    public string Name { get; } = name;

    /// <summary>Whether this voice is selected.</summary>
    [ObservableProperty]
    private bool isSelected = isSelected;
}
