using Ccw.Sports.BoxingTrainer.Domain.Adaptation;

namespace Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;

/// <summary>Localized wording of the post-workout survey: the three questions and the labels of the pace and difficulty answers. Resources are read on every call so the text follows the runtime language.</summary>
public sealed class WorkoutSurveyTexts
{
    /// <summary>Title of the survey page.</summary>
    public string Title => AppResources.SurveyTitle;

    /// <summary>The exertion question.</summary>
    public string ExertionQuestion => AppResources.SurveyExertionQuestion;

    /// <summary>The pace question.</summary>
    public string PacingQuestion => AppResources.SurveyPacingQuestion;

    /// <summary>The difficulty question.</summary>
    public string DifficultyQuestion => AppResources.SurveyDifficultyQuestion;

    /// <summary>The label of a pace answer.</summary>
    public string PacingAnswer(PacingFeedback answer) => answer switch
    {
        PacingFeedback.TooSlow => AppResources.SurveyTooSlow,
        PacingFeedback.Right => AppResources.SurveyJustRight,
        PacingFeedback.TooFast => AppResources.SurveyTooFast,
        _ => throw new ArgumentOutOfRangeException(nameof(answer), answer, "Unknown pace answer."),
    };

    /// <summary>The label of a difficulty answer.</summary>
    public string DifficultyAnswer(DifficultyFeedback answer) => answer switch
    {
        DifficultyFeedback.TooSimple => AppResources.SurveyTooSimple,
        DifficultyFeedback.Right => AppResources.SurveyJustRight,
        DifficultyFeedback.TooComplex => AppResources.SurveyTooComplex,
        _ => throw new ArgumentOutOfRangeException(nameof(answer), answer, "Unknown difficulty answer."),
    };
}
