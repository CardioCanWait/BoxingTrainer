using Ccw.Sports.BoxingTrainer.Maui.Features.Customize.ViewModels;
using Ccw.Sports.BoxingTrainer.Maui.Features.Customize.Views;
using Ccw.Sports.BoxingTrainer.Maui.Features.StartWorkout.ViewModels;
using Ccw.Sports.BoxingTrainer.Maui.Features.StartWorkout.Views;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Customization;
using Ccw.Sports.BoxingTrainer.Maui.Features.About.ViewModels;
using Ccw.Sports.BoxingTrainer.Maui.Features.Survey.ViewModels;
using Ccw.Foundation.DevConsole;

namespace Ccw.Sports.BoxingTrainer.Maui.UiServices.Navigation;

/// <summary>
/// The <see cref="IAppNavigationService"/> over MAUI Shell: it exists so that ViewModels and services never reference <c>Shell.Current</c> directly. Every
/// target goes through one null-safe helper, so each operation does nothing before the Shell exists (headless and unit-test execution) instead of throwing.
/// </summary>
public sealed class AppNavigationService : IAppNavigationService
{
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
    public Task NavigateToVoiceCuesAsync() => TryGoToAsync(AppShell.VoiceCuesRoute);

    /// <inheritdoc />
    public Task NavigateToCustomizeAsync() => TryGoToAsync(AppShell.CustomizeRoute);

    /// <inheritdoc />
    public Task ShowStartWorkoutSheetAsync(StartWorkoutSheetViewModel viewModel, PopupCloser closer)
    {
        ArgumentNullException.ThrowIfNull(viewModel);
        ArgumentNullException.ThrowIfNull(closer);
        return Shell.Current?.Navigation is { } navigation
            ? navigation.PushModalAsync(new StartWorkoutSheetPage(viewModel, closer), false)
            : Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task NavigateToSummaryAsync() => TryGoToAsync(AppShell.SummaryRoute);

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
        if (Shell.Current?.Navigation is not { } navigation)
        {
            return null;
        }

        var closer = new PopupCloser();
        var viewModel = new ValuePickerViewModel(title, spec, current, closer);
        await navigation.PushModalAsync(new ValuePickerPage(viewModel, closer), false);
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

    private static Task TryGoToAsync(string route) =>
        Shell.Current is { } shell ? shell.GoToAsync(route) : Task.CompletedTask;
}
