using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Ccw.Boxing.BoxingTrainer.Maui.Features.Survey.ViewModels;

/// <summary>One tappable answer of a survey question (a number 1 to 10, or a pace or difficulty answer). It knows its label and whether it is the selected one, and reports a tap to the question it belongs to.</summary>
public sealed partial class SurveyChoice(string label, int value, Action<SurveyChoice> onSelected) : ObservableObject
{
    [ObservableProperty]
    private bool isSelected;

    /// <summary>Text on the button.</summary>
    public string Label { get; } = label;

    /// <summary>The answer this choice stands for (the number, or the numeric value of the answer enum).</summary>
    public int Value { get; } = value;

    [RelayCommand]
    private void Select() => onSelected(this);
}
