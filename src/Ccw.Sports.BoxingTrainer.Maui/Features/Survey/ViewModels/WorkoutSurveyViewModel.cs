using Ccw.Sports.BoxingTrainer.Application.Features.Adaptation.Commands;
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
/// View model of the three-question post-workout survey: exertion (1 to 10), how the command pace felt and how difficult the combinations were. Pace and
/// difficulty start on "just right" (no change), exertion must be chosen before the answers can be submitted. Submitting hands a <see cref="WorkoutFeedback"/>
/// for the session named by the <see cref="EntryIdQueryKey"/> navigation query (Shell hands it over through <see cref="IQueryAttributable"/>) to
/// <see cref="FeedbackAdaptationService"/>; a storage problem is shown and can be retried, "Not now" leaves without sending anything.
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

    [ObservableProperty]
    private bool hasFailed;

    /// <summary>Creates the view model with its three questions.</summary>
    public WorkoutSurveyViewModel(FeedbackAdaptationService feedback, IAppNavigationService navigation, IAppLogger logger)
    {
        _feedback = feedback;
        _navigation = navigation;
        _logger = logger;
        Title = AppResources.SurveyTitle;
        Exertion = new SurveyQuestion(AppResources.SurveyExertionQuestion, Enumerable.Range(WorkoutFeedback.MinExertion, WorkoutFeedback.MaxExertion - WorkoutFeedback.MinExertion + 1).Select(n => (n.ToString(System.Globalization.CultureInfo.InvariantCulture), n)));
        Pacing = new SurveyQuestion(
            AppResources.SurveyPacingQuestion,
            Enum.GetValues<PacingFeedback>().Select(a => (PacingAnswer(a), (int)a)),
            (int)PacingFeedback.Right);
        Difficulty = new SurveyQuestion(
            AppResources.SurveyDifficultyQuestion,
            Enum.GetValues<DifficultyFeedback>().Select(a => (DifficultyAnswer(a), (int)a)),
            (int)DifficultyFeedback.Right);
        Exertion.SelectionChanged += (_, _) => SubmitCommand.NotifyCanExecuteChanged();
    }

    /// <summary>Title of the page.</summary>
    public string Title { get; }

    /// <summary>The exertion question (1 to 10).</summary>
    public SurveyQuestion Exertion { get; }

    /// <summary>The pace question.</summary>
    public SurveyQuestion Pacing { get; }

    /// <summary>The difficulty question.</summary>
    public SurveyQuestion Difficulty { get; }

    /// <summary>Takes over the session id the survey was opened for; the navigation service sends it escaped (<see cref="Uri.EscapeDataString(string)"/>), so it is unescaped here once.</summary>
    void IQueryAttributable.ApplyQueryAttributes(IDictionary<string, object> query) =>
        _entryId = query.TryGetValue(EntryIdQueryKey, out var id) && id is string text && !string.IsNullOrWhiteSpace(text) ? Uri.UnescapeDataString(text) : _entryId;

    /// <summary>Enables submitting once the page appears; without a session there is nothing to answer about and the page closes.</summary>
    [RelayCommand]
    private async Task LoadAsync()
    {
        if (_entryId is null)
        {
            await _navigation.NavigateBackAsync();
            return;
        }

        SubmitCommand.NotifyCanExecuteChanged();
    }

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

    private bool CanSubmit() => _entryId is not null && Exertion.SelectedValue is not null;

    [RelayCommand(CanExecute = nameof(CanSubmit))]
    private async Task SubmitAsync()
    {
        HasFailed = false;
        try
        {
            var feedback = new WorkoutFeedback(_entryId!, Exertion.SelectedValue!.Value, (PacingFeedback)Pacing.SelectedValue!.Value, (DifficultyFeedback)Difficulty.SelectedValue!.Value);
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

    [RelayCommand]
    private Task SkipAsync()
    {
        _logger.Info(LogCategory, "UserAction: SurveySkipped");
        return _navigation.NavigateBackAsync();
    }
}
