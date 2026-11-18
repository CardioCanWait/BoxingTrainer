using Ccw.Foundation.Logging.Abstractions;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Ccw.Sports.BoxingTrainer.Maui.Features.StartWorkout.ViewModels;

/// <summary>
/// View model of the shared "Start Workout" pop-up that every list and card shows when a workout is tapped: the workout's title and summary line above three actions in a fixed
/// order, Start (the workout screen, as before), Customize (the customization screen prefilled from this workout) and See Summary (the read-only text summary). Each action closes the
/// pop-up first (only the first tap counts, so a double tap cannot act twice) and then hands the same plan over through <see cref="WorkoutLaunchService"/>, <see cref="WorkoutCustomizeLauncher"/> or <see cref="WorkoutSummaryLauncher"/>, so it behaves
/// identically wherever it was opened. Closing goes through the <see cref="PopupCloser"/> the pop-up view attaches to.
/// </summary>
public sealed partial class StartWorkoutSheetViewModel(
    string title,
    string subtitle,
    WorkoutPlan plan,
    WorkoutLaunchService launcher,
    WorkoutCustomizeLauncher customizeLauncher,
    WorkoutSummaryLauncher summaryLauncher,
    PopupCloser closer,
    IAppLogger logger) : ObservableObject
{
    private const string LogCategory = "StartWorkoutSheet";

    private int _claimed;

    /// <summary>The localized workout title.</summary>
    public string Title { get; } = title;

    /// <summary>The localized summary line, for example "4 rounds · 15 min".</summary>
    public string Subtitle { get; } = subtitle;

    [RelayCommand]
    private Task StartAsync()
    {
        logger.Info(LogCategory, "UserAction: SheetStart");
        return CloseThenAsync(() => launcher.StartAsync(plan));
    }

    [RelayCommand]
    private Task CustomizeAsync()
    {
        logger.Info(LogCategory, "UserAction: SheetCustomize");
        return CloseThenAsync(() => customizeLauncher.OpenAsync(plan));
    }

    [RelayCommand]
    private Task SummaryAsync()
    {
        logger.Info(LogCategory, "UserAction: SheetSummary");
        return CloseThenAsync(() => summaryLauncher.ShowAsync(plan));
    }

    [RelayCommand]
    private Task DismissAsync() => TryClaim() ? closer.CloseAsync() : Task.CompletedTask;

    private async Task CloseThenAsync(Func<Task> action)
    {
        if (!TryClaim())
        {
            return;
        }

        await closer.CloseAsync().ConfigureAwait(true);

        await action().ConfigureAwait(true);
    }

    // The sheet is single-use: the first tap on an action or on the empty area wins, so a double tap or a tap on the area and a button together cannot close twice or act twice.
    private bool TryClaim() => Interlocked.Exchange(ref _claimed, 1) == 0;
}
