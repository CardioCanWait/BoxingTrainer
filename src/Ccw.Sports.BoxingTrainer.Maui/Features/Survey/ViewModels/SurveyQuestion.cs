using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Ccw.Sports.BoxingTrainer.Maui.Features.Survey.ViewModels;

/// <summary>
/// A survey question answered on a slider with one position per answer. The middle answer is selected from the start unless another default is given.
/// While the thumb is dragged (<see cref="SliderPosition"/> moves continuously) the nearest answer is selected and highlighted live, but the thumb is left
/// alone so a slow drag can cross the halfway point; <see cref="SnapCommand"/>, run when the drag ends, moves the thumb onto the selected answer. Tapping a
/// label (<see cref="SurveyChoice"/>) selects that answer and moves the thumb straight onto it. Exactly one answer is selected at any time and
/// <see cref="SelectionChanged"/> is raised whenever the selection changes.
/// </summary>
public sealed partial class SurveyQuestion : ObservableObject
{
    [ObservableProperty]
    private double sliderPosition;

    /// <summary>Creates the question; <paramref name="answers"/> gives the label and value of each position in slider order and <paramref name="defaultValue"/> the pre-selected one, or null for the middle one.</summary>
    public SurveyQuestion(string text, IEnumerable<(string Label, int Value)> answers, int? defaultValue = null)
    {
        Text = text;
        Choices = [.. answers.Select(a => new SurveyChoice(a.Label, a.Value, Select))];
        Select(defaultValue is { } value ? Choices.First(c => c.Value == value) : Choices[Choices.Count / 2], moveSlider: true);
    }

    /// <summary>Raised when the selected answer changes.</summary>
    public event EventHandler? SelectionChanged;

    /// <summary>The question as shown.</summary>
    public string Text { get; }

    /// <summary>The answers in slider order.</summary>
    public IReadOnlyList<SurveyChoice> Choices { get; }

    /// <summary>Highest slider position (the index of the last answer).</summary>
    public int MaximumPosition => Choices.Count - 1;

    /// <summary>The value of the selected answer.</summary>
    public int SelectedValue => Choices.First(c => c.IsSelected).Value;

    partial void OnSliderPositionChanged(double value)
    {
        var index = (int)Math.Round(Math.Clamp(value, 0, MaximumPosition), MidpointRounding.AwayFromZero);
        if (!Choices[index].IsSelected)
        {
            Select(Choices[index], moveSlider: false);
        }
    }

    /// <summary>Moves the thumb onto the selected answer; run when the user releases the thumb.</summary>
    [RelayCommand]
    private void Snap() => SliderPosition = Choices.ToList().FindIndex(c => c.IsSelected);

    private void Select(SurveyChoice choice) => Select(choice, moveSlider: true);

    private void Select(SurveyChoice choice, bool moveSlider)
    {
        foreach (var other in Choices)
        {
            other.IsSelected = ReferenceEquals(other, choice);
        }

        if (moveSlider)
        {
            var position = Choices.ToList().IndexOf(choice);
            if (Math.Abs(SliderPosition - position) > double.Epsilon)
            {
                SliderPosition = position;
            }
        }

        SelectionChanged?.Invoke(this, EventArgs.Empty);
    }
}
