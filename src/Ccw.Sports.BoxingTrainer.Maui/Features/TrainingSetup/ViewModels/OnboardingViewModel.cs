using Ccw.Foundation.Logging.Abstractions;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Onboarding;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Ccw.Sports.BoxingTrainer.Maui.Features.TrainingSetup.ViewModels;

/// <summary>
/// View model of the first-start setup tour: five pages (a welcome that says a few quick setup steps follow, the sports, the stance, the coach, how a workout works) walked with Next and Back. The sport, stance and
/// coach pages use the same view models as the training settings page, so every choice is saved as it is made. Every page can be skipped; skipping or finishing
/// completes the tour through <see cref="OnboardingService"/> once the choices made so far are saved.
/// </summary>
public partial class OnboardingViewModel(SportChoiceViewModel sports, StanceChoiceViewModel stance, CoachSetupViewModel coach, OnboardingService onboarding, IAppLogger logger) : ObservableObject
{
    private const string LogCategory = "Onboarding";
    private const int SportsPage = 1;
    private const int StancePage = 2;
    private const int CoachPage = 3;
    private const int LastPage = 4;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsWelcomePage), nameof(IsSportsPage), nameof(IsStancePage), nameof(IsCoachPage), nameof(IsWorkoutPage), nameof(CanGoBack), nameof(NextText))]
    private int pageIndex;

    /// <summary>The combat sports choice of the second page.</summary>
    public SportChoiceViewModel Sports { get; } = sports;

    /// <summary>The stance choice of the third page.</summary>
    public StanceChoiceViewModel Stance { get; } = stance;

    /// <summary>The coach choices of the fourth page.</summary>
    public CoachSetupViewModel Coach { get; } = coach;

    /// <summary>Whether the welcome page, which says that a few quick setup steps follow, is shown.</summary>
    public bool IsWelcomePage => PageIndex == 0;

    /// <summary>Whether the sport page is shown.</summary>
    public bool IsSportsPage => PageIndex == SportsPage;

    /// <summary>Whether the stance page is shown.</summary>
    public bool IsStancePage => PageIndex == StancePage;

    /// <summary>Whether the coach page is shown.</summary>
    public bool IsCoachPage => PageIndex == CoachPage;

    /// <summary>Whether the page about training is shown.</summary>
    public bool IsWorkoutPage => PageIndex == LastPage;

    /// <summary>Whether there is a previous page.</summary>
    public bool CanGoBack => PageIndex > 0;

    /// <summary>The label of the forward button: it finishes the tour on the last page.</summary>
    public string NextText => IsWorkoutPage ? AppResources.OnboardingStart : AppResources.OnboardingNext;

    [RelayCommand]
    private Task LoadAsync()
    {
        Stance.LoadCommand.Execute(null);
        return Task.WhenAll(Sports.LoadCommand.ExecuteAsync(null), Coach.LoadCommand.ExecuteAsync(null));
    }

    [RelayCommand]
    private Task NextAsync()
    {
        if (IsWorkoutPage)
        {
            logger.Info(LogCategory, "UserAction: FinishTour");
            return CompleteAsync();
        }

        PageIndex++;
        return Task.CompletedTask;
    }

    [RelayCommand]
    private void Back()
    {
        if (CanGoBack)
        {
            PageIndex--;
        }
    }

    [RelayCommand]
    private Task SkipAsync()
    {
        logger.Info(LogCategory, $"UserAction: SkipTour on page {PageIndex + 1}");
        return CompleteAsync();
    }

    /// <summary>
    /// Completes the tour once the choices are saved. A save that fails during this wait returns to its page, where the error is shown; leaving again
    /// completes the tour, so a device that cannot save never traps the user.
    /// </summary>
    private async Task CompleteAsync()
    {
        var sportsHadFailed = Sports.HasSaveFailed;
        var coachHadFailed = Coach.HasSaveFailed;
        Task sports;
        Task coach;
        do
        {
            sports = Sports.PendingSave;
            coach = Coach.PendingSave;
            await Task.WhenAll(sports, coach);
        }
        while (!ReferenceEquals(sports, Sports.PendingSave) || !ReferenceEquals(coach, Coach.PendingSave));

        if (Sports.HasSaveFailed && !sportsHadFailed)
        {
            PageIndex = SportsPage;
        }
        else if (Coach.HasSaveFailed && !coachHadFailed)
        {
            PageIndex = CoachPage;
        }
        else
        {
            onboarding.Complete();
        }
    }
}
