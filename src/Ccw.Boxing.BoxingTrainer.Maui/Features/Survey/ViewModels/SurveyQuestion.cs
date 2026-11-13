namespace Ccw.Boxing.BoxingTrainer.Maui.Features.Survey.ViewModels;

/// <summary>A survey question with its mutually exclusive answers. Selecting an answer deselects the others and raises <see cref="SelectionChanged"/>; an optional default answer is selected from the start.</summary>
public sealed class SurveyQuestion
{
    /// <summary>Creates the question; <paramref name="answers"/> gives the label and value of each choice in display order and <paramref name="defaultValue"/> the pre-selected one, or null for none.</summary>
    public SurveyQuestion(string text, IEnumerable<(string Label, int Value)> answers, int? defaultValue = null)
    {
        Text = text;
        Choices = [.. answers.Select(a => new SurveyChoice(a.Label, a.Value, Select))];
        if (defaultValue is { } value)
        {
            Select(Choices.First(c => c.Value == value));
        }
    }

    /// <summary>Raised when the selected answer changes.</summary>
    public event EventHandler? SelectionChanged;

    /// <summary>The question as shown.</summary>
    public string Text { get; }

    /// <summary>The answers in display order.</summary>
    public IReadOnlyList<SurveyChoice> Choices { get; }

    /// <summary>The value of the selected answer, or null before one was chosen.</summary>
    public int? SelectedValue => Choices.FirstOrDefault(c => c.IsSelected)?.Value;

    private void Select(SurveyChoice choice)
    {
        foreach (var other in Choices)
        {
            other.IsSelected = ReferenceEquals(other, choice);
        }

        SelectionChanged?.Invoke(this, EventArgs.Empty);
    }
}
