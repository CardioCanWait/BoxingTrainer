using Ccw.Sports.BoxingTrainer.Application.Features.Adaptation.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Adaptation.Queries;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Adaptation;
using Ccw.Sports.BoxingTrainer.Application.Features.Adaptation.Services;
using Ccw.Sports.BoxingTrainer.Domain.Adaptation;
using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Navigation;
using Ccw.Foundation.Logging.Abstractions;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Ccw.Sports.BoxingTrainer.Maui.Features.Survey.ViewModels;

/// <summary>
/// View model of the two-question post-workout survey: how the command pace felt and how complex the combinations were, each a
/// three-position slider that starts in the middle ("just right", no change). There is a single way to finish: saving the answers for the session named by
/// the <see cref="EntryIdQueryKey"/> navigation query (Shell hands it over through <see cref="IQueryAttributable"/>) through <see cref="FeedbackAdaptationService"/>,
/// which applies them to the next workouts. <see cref="NextWorkoutText"/> says, under the button, how the selected answers change the next workout. The page's Back handling runs the same <see cref="SubmitCommand"/>, so the answers are always stored; a storage
/// problem is shown and can be retried.
/// </summary>
public partial class WorkoutSurveyViewModel : ObservableObject, IQueryAttributable
{
    /// <summary>Navigation query key that carries the id of the recorded session the survey is about.</summary>
    public const string EntryIdQueryKey = "entryId";

    private const string LogCategory = "Survey";

    private readonly FeedbackAdaptationService _feedback;
    private readonly IAppNavigationService _navigation;
    private readonly IAppLogger _logger;
    private string? _entryId;

    private FeedbackBaseline? _baseline;

    [ObservableProperty]
    private bool hasFailed;

    [ObservableProperty]
    private string? nextWorkoutText;

    /// <summary>Creates the view model with its two questions.</summary>
    public WorkoutSurveyViewModel(FeedbackAdaptationService feedback, IAppNavigationService navigation, IAppLogger logger)
    {
        _feedback = feedback;
        _navigation = navigation;
        _logger = logger;
        Title = AppResources.SurveyTitle;
        Pacing = new SurveyQuestion(
            AppResources.SurveyPacingQuestion,
            Enum.GetValues<PacingFeedback>().Select(a => (PacingAnswer(a), (int)a)),
            (int)PacingFeedback.Right);
        Difficulty = new SurveyQuestion(
            AppResources.SurveyDifficultyQuestion,
            Enum.GetValues<DifficultyFeedback>().Select(a => (DifficultyAnswer(a), (int)a)),
            (int)DifficultyFeedback.Right);
        Questions = [Pacing, Difficulty];
        foreach (var question in Questions)
        {
            question.PropertyChanged += (_, change) =>
            {
                if (change.PropertyName == nameof(SurveyQuestion.SelectedValue))
                {
                    DescribeNextWorkout();
                }
            };
        }
    }

    /// <summary>Title of the page.</summary>
    public string Title { get; }

    /// <summary>The two questions in display order: pace, combinations.</summary>
    public IReadOnlyList<SurveyQuestion> Questions { get; }

    /// <summary>The pace question.</summary>
    public SurveyQuestion Pacing { get; }

    /// <summary>The difficulty question.</summary>
    public SurveyQuestion Difficulty { get; }

    /// <summary>Takes over the session id the survey was opened for; the navigation service sends it escaped (<see cref="Uri.EscapeDataString(string)"/>), so it is unescaped here once.</summary>
    void IQueryAttributable.ApplyQueryAttributes(IDictionary<string, object> query) =>
        _entryId = query.TryGetValue(EntryIdQueryKey, out var id) && id is string text && !string.IsNullOrWhiteSpace(text) ? Uri.UnescapeDataString(text) : _entryId;

    /// <summary>Without a session there is nothing to answer about and the page closes.</summary>
    [RelayCommand]
    private async Task LoadAsync()
    {
        if (_entryId is null)
        {
            await _navigation.NavigateBackAsync();
            return;
        }

        SubmitCommand.NotifyCanExecuteChanged();
        try
        {
            _baseline = await _feedback.Handle(new GetFeedbackBaselineQuery(_entryId), CancellationToken.None);
        }
        catch (Exception exception) when (exception is UserDataStoreException or DomainValidationException)
        {
            // Only the explanation is lost; saving reports its own failure.
            _logger.Error(LogCategory, "The next workout could not be described.", exception);
            _baseline = null;
        }

        DescribeNextWorkout();
    }

    private void DescribeNextWorkout() => NextWorkoutText = _baseline is null
        ? null
        : PureAdaptationEngine.Describe(_baseline, (PacingFeedback)Pacing.SelectedValue, (DifficultyFeedback)Difficulty.SelectedValue) switch
        {
            NextWorkoutChange.Same => AppResources.SurveyNextSame,
            NextWorkoutChange.Harder => AppResources.SurveyNextHarder,
            NextWorkoutChange.Easier => AppResources.SurveyNextEasier,
            NextWorkoutChange.FasterWithSimplerCombinations => AppResources.SurveyNextFasterSimpler,
            NextWorkoutChange.SlowerWithMoreComplexCombinations => AppResources.SurveyNextSlowerComplex,
            var change => throw new InvalidOperationException($"No text for {change}."),
        };

    private static string PacingAnswer(PacingFeedback answer) => answer switch
    {
        PacingFeedback.TooSlow => AppResources.SurveyTooSlow,
        PacingFeedback.Right => AppResources.SurveyJustRight,
        PacingFeedback.TooFast => AppResources.SurveyTooFast,
        _ => throw new ArgumentOutOfRangeException(nameof(answer), answer, "Unknown pace answer."),
    };

    private static string DifficultyAnswer(DifficultyFeedback answer) => answer switch
    {
        DifficultyFeedback.TooSimple => AppResources.SurveyTooSimple,
        DifficultyFeedback.Right => AppResources.SurveyJustRight,
        DifficultyFeedback.TooComplex => AppResources.SurveyTooComplex,
        _ => throw new ArgumentOutOfRangeException(nameof(answer), answer, "Unknown difficulty answer."),
    };

    private bool CanSubmit() => _entryId is not null;

    [RelayCommand(CanExecute = nameof(CanSubmit))]
    private async Task SubmitAsync()
    {
        HasFailed = false;
        try
        {
            var feedback = new WorkoutFeedback(_entryId!, (PacingFeedback)Pacing.SelectedValue, (DifficultyFeedback)Difficulty.SelectedValue);
            _ = await _feedback.Handle(new SubmitWorkoutFeedbackCommand(feedback), CancellationToken.None);
            _logger.Info(LogCategory, "UserAction: SurveySubmitted");
        }
        catch (Exception exception) when (exception is UserDataStoreException or DomainValidationException)
        {
            _logger.Error(LogCategory, "The workout feedback could not be saved.", exception);
            HasFailed = true;
            return;
        }

        await _navigation.NavigateBackAsync();
    }
}
