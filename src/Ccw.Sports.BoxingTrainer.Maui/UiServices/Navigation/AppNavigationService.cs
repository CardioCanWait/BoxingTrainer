using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Maui.Features.Customize.ViewModels;
using Ccw.Sports.BoxingTrainer.Maui.Features.Customize.Views;
using Ccw.Sports.BoxingTrainer.Maui.Features.StartWorkout.ViewModels;
using Ccw.Sports.BoxingTrainer.Maui.Features.StartWorkout.Views;
using Ccw.Sports.BoxingTrainer.Maui.Features.TrainingSetup.ViewModels;
using Ccw.Sports.BoxingTrainer.Maui.Features.TrainingSetup.Views;
using Ccw.Sports.BoxingTrainer.Maui.Features.Summary.ViewModels;
using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Extensions;
using CommunityToolkit.Maui.Views;
using Microsoft.Maui.Controls.Shapes;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Customization;
using Ccw.Sports.BoxingTrainer.Maui.Features.About.ViewModels;
using Ccw.Sports.BoxingTrainer.Maui.Features.Survey.ViewModels;
using Ccw.Foundation.DevConsole;

namespace Ccw.Sports.BoxingTrainer.Maui.UiServices.Navigation;

/// <summary>
/// The <see cref="IAppNavigationService"/> over MAUI Shell: it exists so that ViewModels and services never reference <c>Shell.Current</c> directly. Every
/// target goes through one null-safe helper, so each operation does nothing before the Shell exists (headless and unit-test execution) instead of throwing.
/// The punch guide it opens takes its names from <see cref="WorkoutTexts"/>.
/// </summary>
public sealed class AppNavigationService(WorkoutTexts? workoutTexts = null) : IAppNavigationService
{
    private readonly WorkoutTexts _workoutTexts = workoutTexts ?? new WorkoutTexts();
    private int _sheetOpen;

    /// <inheritdoc />
    public Task NavigateToDevConsoleAsync() => TryGoToAsync(nameof(DevConsolePage));

    /// <inheritdoc />
    public Task NavigateToAboutAsync() => TryGoToAsync(AppShell.AboutRoute);

    /// <inheritdoc />
    public Task NavigateToReleaseHistoryAsync() =>
        TryGoToAsync($"{AppShell.AboutRoute}?{AboutPrivacyViewModel.TabQueryKey}={AboutPrivacyViewModel.AboutTabQueryValue}");

    /// <inheritdoc />
    public Task NavigateToNotificationsAsync() => TryGoToAsync(AppShell.NotificationsRoute);

    /// <inheritdoc />
    public Task NavigateToWidgetsAsync() => TryGoToAsync(AppShell.WidgetsRoute);

    /// <inheritdoc />
    public Task NavigateToTrainingSettingsAsync() => TryGoToAsync(AppShell.TrainingSettingsRoute);

    /// <inheritdoc />
    public Task ShowPunchGuideAsync()
    {
        if (CurrentPage() is not { } page)
        {
            return Task.CompletedTask;
        }

        var closer = new PopupCloser();
        return ShowSheetAsync(new PunchGuideView(new PunchGuideViewModel(closer, _workoutTexts), closer, page.Height));
    }

    /// <inheritdoc />
    public Task NavigateToCustomizeAsync(WorkoutPlan? plan = null) =>
        plan is null
            ? TryGoToAsync(AppShell.CustomizeRoute)
            : TryGoToAsync(AppShell.CustomizeRoute, new Dictionary<string, object> { [CustomizeViewModel.PlanQueryKey] = plan });

    /// <inheritdoc />
    public Task ShowStartWorkoutSheetAsync(StartWorkoutSheetViewModel viewModel, PopupCloser closer)
    {
        ArgumentNullException.ThrowIfNull(viewModel);
        ArgumentNullException.ThrowIfNull(closer);
        return ShowSheetAsync(new StartWorkoutSheetView(viewModel, closer));
    }

    /// <inheritdoc />
    public Task NavigateToSummaryAsync(WorkoutPlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        return TryGoToAsync(AppShell.SummaryRoute, new Dictionary<string, object> { [WorkoutSummaryViewModel.PlanQueryKey] = plan });
    }

    /// <inheritdoc />
    public Task NavigateToActiveWorkoutAsync() => TryGoToAsync(AppShell.ActiveWorkoutRoute);

    /// <inheritdoc />
    public Task NavigateToSurveyAsync(string historyEntryId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(historyEntryId);
        return TryGoToAsync($"../{AppShell.SurveyRoute}?{WorkoutSurveyViewModel.EntryIdQueryKey}={Uri.EscapeDataString(historyEntryId)}");
    }

    /// <inheritdoc />
    public Task NavigateBackAsync() => TryGoToAsync("..");

    /// <inheritdoc />
    public Task ShowMessageAsync(string title, string message, string dismiss) =>
        Shell.Current is { } shell ? shell.DisplayAlertAsync(title, message, dismiss) : Task.CompletedTask;

    /// <inheritdoc />
    public async Task<int?> PickValueAsync(string title, WheelPickerSpec spec, int current)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentNullException.ThrowIfNull(spec);
        var closer = new PopupCloser();
        var viewModel = new ValuePickerViewModel(title, spec, current, closer);
        if (!await ShowSheetAsync(new ValuePickerView(viewModel, closer)))
        {
            return null;
        }

        return await viewModel.Result;
    }

    /// <inheritdoc />
    public void CloseFlyout()
    {
        if (Shell.Current is { } shell)
        {
            shell.FlyoutIsPresented = false;
        }
    }

    /// <summary>
    /// Shows a bottom-sheet popup over the page that is on screen (the page stays visible, dimmed, around it) and completes when the popup has closed; returns <see langword="false"/> when there is no page yet
    /// (headless and unit-test execution) or another sheet is already open, so a double tap never stacks two sheets.
    /// </summary>
    private async Task<bool> ShowSheetAsync(Popup popup)
    {
        if (CurrentPage() is not { } page || Interlocked.Exchange(ref _sheetOpen, 1) == 1)
        {
            return false;
        }

        var options = new PopupOptions
        {
            CanBeDismissedByTappingOutsideOfPopup = true,
            PageOverlayColor = Microsoft.Maui.Controls.Application.Current?.Resources.TryGetValue("PopupScrim", out var scrim) == true && scrim is Color color ? color : Colors.Transparent,
            Shape = new RoundRectangle { CornerRadius = new CornerRadius(24) },
        };
        try
        {
            await page.ShowPopupAsync(popup, options);
            return true;
        }
        finally
        {
            Volatile.Write(ref _sheetOpen, 0);
        }
    }

    // The page on screen: the Shell's current page, or the window's page before the Shell is shown (the first-start setup tour).
    private static Page? CurrentPage() =>
        Shell.Current?.CurrentPage ?? Microsoft.Maui.Controls.Application.Current?.Windows.FirstOrDefault()?.Page;

    private static Task TryGoToAsync(string route, IDictionary<string, object>? parameters = null) =>
        Shell.Current is { } shell
            ? (parameters is null ? shell.GoToAsync(route) : shell.GoToAsync(route, parameters))
            : Task.CompletedTask;
}
