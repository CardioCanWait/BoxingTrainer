using Ccw.Sports.BoxingTrainer.Application.Features.Home.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Home.Services;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Home;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Navigation;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;
using Ccw.Foundation.Logging.Abstractions;
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Ccw.Sports.BoxingTrainer.Maui.Features.Home.ViewModels;

/// <summary>
/// View model of the home screen. It asks <see cref="HomeService"/> for the recommended workout and the goal workouts, shows it as the prominent "Recommended for You" card and
/// starts it with the Start button through <see cref="WorkoutLaunchService"/>; tapping the card or a goal card opens the shared Start Workout pop-up through <see cref="StartWorkoutSheetService"/>. A failure to prepare a workout shows a retry prompt instead of an empty card.
/// </summary>
public partial class HomeViewModel(HomeService home, WorkoutTexts texts, WorkoutLaunchService launcher, StartWorkoutSheetService sheet, IAppNavigationService navigation, IAppLogger logger) : ObservableObject
{
    private const string LogCategory = "Home";

    private WorkoutPlan? _plan;

    [ObservableProperty]
    private bool isBusy;

    [ObservableProperty]
    private bool hasRecommendation;

    [ObservableProperty]
    private bool hasFailed;

    [ObservableProperty]
    private bool hasGoalCards;

    /// <summary>The compact goal cards (technique, coordination, high intensity, aerobic) shown under the recommendation.</summary>
    public ObservableCollection<GoalCard> GoalCards { get; } = [];

    [ObservableProperty]
    private string cardTitle = string.Empty;

    [ObservableProperty]
    private string cardSummary = string.Empty;

    [ObservableProperty]
    private string cardReason = string.Empty;

    [RelayCommand]
    private async Task LoadAsync()
    {
        IsBusy = !HasRecommendation;
        HasFailed = false;
        try
        {
            var start = await home.Handle(new GetRecommendedStartQuery(), CancellationToken.None);
            _plan = start.Plan;
            var card = texts.CreateCard(start.Plan);
            CardTitle = card.Title;
            CardSummary = card.Subtitle;
            CardReason = texts.ReasonText(start.Recommendation.Reason);
            HasRecommendation = true;
            await LoadGoalCardsAsync();
        }
        catch (Exception exception)
        {
            logger.Error(LogCategory, "Preparing the recommended workout failed.", exception);
            HasRecommendation = false;
            HasFailed = true;
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// <summary>Loads the goal cards; a failure only hides the row, it never hides the recommendation.</summary>
    private async Task LoadGoalCardsAsync()
    {
        try
        {
            var goals = await home.Handle(new GetGoalWorkoutsQuery(), CancellationToken.None);
            GoalCards.Clear();
            foreach (var goal in goals)
            {
                GoalCards.Add(texts.CreateGoalCard(goal.Objective, goal.Plan, GoalCards.Count));
            }
        }
        catch (Exception exception)
        {
            logger.Error(LogCategory, "Preparing the goal workouts failed.", exception);
            GoalCards.Clear();
        }

        HasGoalCards = GoalCards.Count > 0;
    }

    [RelayCommand]
    private async Task OpenGoalAsync(GoalCard? card)
    {
        if (card is null)
        {
            return;
        }

        logger.Info(LogCategory, "UserAction: OpenGoalCard");
        await sheet.ShowAsync(card.Title, card.Summary, card.Plan);
    }

    [RelayCommand]
    private async Task StartRecommendedAsync()
    {
        if (_plan is null)
        {
            return;
        }

        logger.Info(LogCategory, "UserAction: StartRecommended");
        await launcher.StartAsync(_plan);
    }

    [RelayCommand]
    private async Task OpenSheetAsync()
    {
        if (_plan is null)
        {
            return;
        }

        logger.Info(LogCategory, "UserAction: OpenRecommendedSheet");
        await sheet.ShowAsync(CardTitle, CardSummary, _plan);
    }

    [RelayCommand]
    private Task OpenCustomizeAsync()
    {
        logger.Info(LogCategory, "UserAction: OpenCustomize");
        return navigation.NavigateToCustomizeAsync();
    }
}
