using Ccw.Foundation.Logging.Abstractions;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Onboarding;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Ccw.Sports.BoxingTrainer.Maui.Features.TrainingSetup.ViewModels;

/// <summary>
/// View model of the first-start setup tour: four pages (what the app does, the sports, the coach, how a workout works) walked with Next and Back. The sport and
/// coach pages use the same view models as the training settings page, so every choice is saved as it is made. Every page can be skipped; skipping or finishing
/// completes the tour through <see cref="OnboardingService"/> and keeps the choices made so far.
/// </summary>
public partial class OnboardingViewModel(SportChoiceViewModel sports, CoachSetupViewModel coach, OnboardingService onboarding, IAppLogger logger) : ObservableObject
{
    private const string LogCategory = "Onboarding";
    private const int LastPage = 3;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsWelcomePage), nameof(IsSportsPage), nameof(IsCoachPage), nameof(IsWorkoutPage), nameof(CanGoBack), nameof(NextText))]
    private int pageIndex;

    /// <summary>The combat sports choice of the second page.</summary>
    public SportChoiceViewModel Sports { get; } = sports;

    /// <summary>The coach choices of the third page.</summary>
    public CoachSetupViewModel Coach { get; } = coach;

    /// <summary>Whether the page that says what the app does is shown.</summary>
    public bool IsWelcomePage => PageIndex == 0;

    /// <summary>Whether the sport page is shown.</summary>
    public bool IsSportsPage => PageIndex == 1;

    /// <summary>Whether the coach page is shown.</summary>
    public bool IsCoachPage => PageIndex == 2;

    /// <summary>Whether the page about training is shown.</summary>
    public bool IsWorkoutPage => PageIndex == LastPage;

    /// <summary>Whether there is a previous page.</summary>
    public bool CanGoBack => PageIndex > 0;

    /// <summary>The label of the forward button: it finishes the tour on the last page.</summary>
    public string NextText => IsWorkoutPage ? AppResources.OnboardingStart : AppResources.OnboardingNext;

    [RelayCommand]
    private Task LoadAsync() => Task.WhenAll(Sports.LoadCommand.ExecuteAsync(null), Coach.LoadCommand.ExecuteAsync(null));

    [RelayCommand]
    private void Next()
    {
        if (IsWorkoutPage)
        {
            logger.Info(LogCategory, "UserAction: FinishTour");
            onboarding.Complete();
            return;
        }

        PageIndex++;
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
    private void Skip()
    {
        logger.Info(LogCategory, $"UserAction: SkipTour on page {PageIndex + 1}");
        onboarding.Complete();
    }
}
