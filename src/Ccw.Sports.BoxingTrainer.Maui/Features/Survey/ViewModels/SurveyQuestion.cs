using CommunityToolkit.Mvvm.ComponentModel;

namespace Ccw.Sports.BoxingTrainer.Maui.Features.Survey.ViewModels;

/// <summary>
/// A survey question answered on a slider with one snapping position per answer. The middle answer is selected from the start unless another default is
/// given. Moving the slider (<see cref="SliderPosition"/>) or tapping a label (<see cref="SurveyChoice"/>) selects exactly one answer, deselects the others and
/// raises <see cref="SelectionChanged"/>; the slider position and the selected answer always agree.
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
        Select(defaultValue is { } value ? Choices.First(c => c.Value == value) : Choices[Choices.Count / 2]);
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
            Select(Choices[index]);
        }
        else if (Math.Abs(value - index) > double.Epsilon)
        {
            SliderPosition = index;
        }
    }

    private void Select(SurveyChoice choice)
    {
        foreach (var other in Choices)
        {
            other.IsSelected = ReferenceEquals(other, choice);
        }

        var position = Choices.ToList().IndexOf(choice);
        if (Math.Abs(SliderPosition - position) > double.Epsilon)
        {
            SliderPosition = position;
        }

        SelectionChanged?.Invoke(this, EventArgs.Empty);
    }
}
