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
/// View model of the home screen. It asks <see cref="DailyHomeWorkoutProposalService"/> for today's catalog plans, shows the first as the prominent hero and the rest as compact cards,
/// starts the hero through <see cref="WorkoutLaunchService"/>, and opens any card in the shared Start Workout pop-up through <see cref="StartWorkoutSheetService"/>. A failure to prepare proposals shows a retry prompt instead of empty cards.
/// </summary>
public partial class HomeViewModel(DailyHomeWorkoutProposalService proposals, WorkoutTexts texts, WorkoutLaunchService launcher, StartWorkoutSheetService sheet, IAppNavigationService navigation, IAppLogger logger, TimeProvider time) : ObservableObject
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

    /// <summary>The four compact daily workout proposals shown below the featured workout.</summary>
    public ObservableCollection<GoalCard> GoalCards { get; } = [];

    [ObservableProperty]
    private string cardTitle = string.Empty;

    [ObservableProperty]
    private string cardSummary = string.Empty;

    [ObservableProperty]
    private string heroImage = string.Empty;

    [RelayCommand]
    private async Task LoadAsync()
    {
        IsBusy = !HasRecommendation;
        HasFailed = false;
        try
        {
            var daily = await proposals.Handle(new GetDailyHomeWorkoutProposalsQuery(), CancellationToken.None);
            if (daily.Plans.Count == 0)
            {
                throw new InvalidOperationException("The daily Home proposal set is empty.");
            }

            _plan = daily.Plans[0];
            var images = WorkoutTexts.HomeCardImageSet(DateOnly.FromDateTime(time.GetLocalNow().DateTime), daily.Plans.Count);
            HeroImage = images[0];
            var card = texts.CreateProposalHeroCard(_plan);
            CardTitle = card.Title;
            CardSummary = card.Subtitle;
            HasRecommendation = true;
            LoadProposalCards(daily.Plans.Skip(1).ToArray(), images.Skip(1).ToArray());
        }
        catch (Exception exception)
        {
            logger.Error(LogCategory, "Preparing today's Home workout proposals failed.", exception);
            _plan = null;
            CardTitle = string.Empty;
            CardSummary = string.Empty;
            HasRecommendation = false;
            GoalCards.Clear();
            HasGoalCards = false;
            HasFailed = true;
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// <summary>Shows the remaining daily proposals in the compact Home card grid.</summary>
    private void LoadProposalCards(IReadOnlyList<WorkoutPlan> plans, IReadOnlyList<string> images)
    {
        GoalCards.Clear();
        for (var index = 0; index < Math.Min(plans.Count, images.Count); index++)
        {
            GoalCards.Add(texts.CreateProposalCard(plans[index], index, images[index]));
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

        logger.Info(LogCategory, "UserAction: OpenDailyProposalCard");
        await sheet.ShowAsync(card.Title, card.Summary, card.Plan);
    }

    [RelayCommand]
    private async Task StartRecommendedAsync()
    {
        if (_plan is null)
        {
            return;
        }

        logger.Info(LogCategory, "UserAction: StartDailyFeaturedWorkout");
        await launcher.StartAsync(_plan);
    }

    [RelayCommand]
    private async Task OpenSheetAsync()
    {
        if (_plan is null)
        {
            return;
        }

        logger.Info(LogCategory, "UserAction: OpenDailyFeaturedSheet");
        await sheet.ShowAsync(CardTitle, CardSummary, _plan);
    }

    [RelayCommand]
    private Task OpenCustomizeAsync()
    {
        logger.Info(LogCategory, "UserAction: OpenCustomize");
        return navigation.NavigateToCustomizeAsync();
    }
}
