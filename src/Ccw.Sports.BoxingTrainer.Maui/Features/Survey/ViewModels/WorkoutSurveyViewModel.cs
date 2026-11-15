using Ccw.Sports.BoxingTrainer.Application.Features.Adaptation.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Adaptation.Services;
using Ccw.Sports.BoxingTrainer.Domain.Adaptation;
using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Navigation;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;
using Ccw.Foundation.Logging.Abstractions;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Ccw.Sports.BoxingTrainer.Maui.Features.Survey.ViewModels;

/// <summary>
/// View model of the three-question post-workout survey: exertion (1 to 10), how the command pace felt and how difficult the combinations were. Pace and
/// difficulty start on "just right" (no change), exertion must be chosen before the answers can be submitted. Submitting hands a <see cref="WorkoutFeedback"/>
/// for the session remembered by <see cref="WorkoutSurveyLauncher"/> to <see cref="FeedbackAdaptationService"/>; a storage problem is shown and can be retried,
/// "Not now" leaves without sending anything.
/// </summary>
public partial class WorkoutSurveyViewModel : ObservableObject
{
    private const string LogCategory = "Survey";

    private readonly FeedbackAdaptationService _feedback;
    private readonly WorkoutSurveyLauncher _launcher;
    private readonly AppNavigationService _navigation;
    private readonly IAppLogger _logger;
    private string? _entryId;

    [ObservableProperty]
    private bool hasFailed;

    /// <summary>Creates the view model with its three questions.</summary>
    public WorkoutSurveyViewModel(FeedbackAdaptationService feedback, WorkoutSurveyLauncher launcher, WorkoutSurveyTexts texts, AppNavigationService navigation, IAppLogger logger)
    {
        _feedback = feedback;
        _launcher = launcher;
        _navigation = navigation;
        _logger = logger;
        Title = texts.Title;
        Exertion = new SurveyQuestion(texts.ExertionQuestion, Enumerable.Range(WorkoutFeedback.MinExertion, WorkoutFeedback.MaxExertion - WorkoutFeedback.MinExertion + 1).Select(n => (n.ToString(System.Globalization.CultureInfo.InvariantCulture), n)));
        Pacing = new SurveyQuestion(
            texts.PacingQuestion,
            Enum.GetValues<PacingFeedback>().Select(a => (texts.PacingAnswer(a), (int)a)),
            (int)PacingFeedback.Right);
        Difficulty = new SurveyQuestion(
            texts.DifficultyQuestion,
            Enum.GetValues<DifficultyFeedback>().Select(a => (texts.DifficultyAnswer(a), (int)a)),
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

    /// <summary>Takes over the remembered session when the page appears; without one there is nothing to answer about and the page closes.</summary>
    [RelayCommand]
    private async Task LoadAsync()
    {
        _entryId ??= _launcher.Take();
        if (_entryId is null)
        {
            await _navigation.NavigateBackAsync();
            return;
        }

        SubmitCommand.NotifyCanExecuteChanged();
    }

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
