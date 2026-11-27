using Ccw.Foundation.Logging.Abstractions;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services;
using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Navigation;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Workouts;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Ccw.Sports.BoxingTrainer.Maui.Features.StartWorkout.ViewModels;

/// <summary>
/// View model of the shared "Start Workout" pop-up that every list and card shows when a workout is tapped: the workout's title and summary line, a switch for its
/// warm-up and one for its cool-down (each only when the workout has that block; the choice is saved and the summary length follows it), above three actions in a fixed
/// order, Start (the workout screen), Customize (the customization screen prefilled from this workout) and See Summary (the read-only text summary). Each action closes the
/// pop-up first (only the first tap counts, so a double tap cannot act twice) and then hands the same plan over through <see cref="WorkoutLaunchService"/> or <see cref="IAppNavigationService"/>, so it behaves
/// identically wherever it was opened. Closing goes through the <see cref="PopupCloser"/> the pop-up view attaches to.
/// </summary>
public sealed partial class StartWorkoutSheetViewModel : ObservableObject
{
    private const string LogCategory = "StartWorkoutSheet";

    private readonly string _givenSubtitle;
    private readonly WorkoutPlan _plan;
    private readonly WorkoutLaunchService _launcher;
    private readonly IAppNavigationService _navigation;
    private readonly UserPreferencesService _preferences;
    private readonly WorkoutTexts _texts;
    private readonly PopupCloser _closer;
    private readonly IAppLogger _logger;

    private Task _saving = Task.CompletedTask;
    private int _claimed;

    [ObservableProperty]
    private string subtitle;

    [ObservableProperty]
    private bool includeWarmUp;

    [ObservableProperty]
    private bool includeCoolDown;

    /// <summary>Creates the view model for one workout with the saved choice of optional blocks.</summary>
    public StartWorkoutSheetViewModel(
        string title,
        string subtitle,
        WorkoutPlan plan,
        UserPreferences choice,
        WorkoutLaunchService launcher,
        IAppNavigationService navigation,
        UserPreferencesService preferences,
        WorkoutTexts texts,
        PopupCloser closer,
        IAppLogger logger)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(choice);
        Title = title;
        _givenSubtitle = subtitle;
        _plan = plan;
        _launcher = launcher;
        _navigation = navigation;
        _preferences = preferences;
        _texts = texts;
        _closer = closer;
        _logger = logger;
        includeWarmUp = choice.IncludeWarmUp;
        includeCoolDown = choice.IncludeCoolDown;
        this.subtitle = SubtitleForChoice();
    }

    /// <summary>The localized workout title.</summary>
    public string Title { get; }

    /// <summary>Whether this workout has a warm-up that can be switched off.</summary>
    public bool HasWarmUp => _plan.WarmUp is not null;

    /// <summary>Whether this workout has a cool-down that can be switched off.</summary>
    public bool HasCoolDown => _plan.CoolDown is not null;

    partial void OnIncludeWarmUpChanged(bool value) => ChoiceChanged();

    partial void OnIncludeCoolDownChanged(bool value) => ChoiceChanged();

    private void ChoiceChanged()
    {
        Subtitle = SubtitleForChoice();
        _saving = SaveAsync(_saving, IncludeWarmUp, IncludeCoolDown);
    }

    // The caller's summary line is kept as it is unless it is a standard one of the whole workout (with or without the sport), which then follows the switches.
    private string SubtitleForChoice()
    {
        var chosen = PureOptionalBlocks.Apply(_plan, IncludeWarmUp, IncludeCoolDown);
        if (_givenSubtitle == _texts.Summary(_plan))
        {
            return _texts.Summary(chosen);
        }

        return _givenSubtitle == _texts.SportSummary(_plan) ? _texts.SportSummary(chosen) : _givenSubtitle;
    }

    private async Task SaveAsync(Task previous, bool warmUp, bool coolDown)
    {
        await previous.ConfigureAwait(true);
        try
        {
            var current = await _preferences.Handle(new GetUserPreferencesQuery()).ConfigureAwait(true);
            await _preferences.Handle(new SaveUserPreferencesCommand(current.WithOptionalBlocks(warmUp, coolDown))).ConfigureAwait(true);
        }
        catch (UserDataStoreException exception)
        {
            _logger.Error(LogCategory, "The warm-up and cool-down choice could not be saved.", exception);
        }
    }

    [RelayCommand]
    private Task StartAsync()
    {
        _logger.Info(LogCategory, "UserAction: SheetStart");
        return CloseThenAsync(async () =>
        {
            // The choice shown on the pop-up applies even when it could not be saved; the save still finishes first, for the next start.
            await _saving.ConfigureAwait(true);
            await _launcher.StartAsync(_plan, IncludeWarmUp, IncludeCoolDown).ConfigureAwait(true);
        });
    }

    [RelayCommand]
    private Task CustomizeAsync()
    {
        _logger.Info(LogCategory, "UserAction: SheetCustomize");
        return CloseThenAsync(() => _navigation.NavigateToCustomizeAsync(_plan));
    }

    [RelayCommand]
    private Task SummaryAsync()
    {
        _logger.Info(LogCategory, "UserAction: SheetSummary");
        return CloseThenAsync(() => _navigation.NavigateToSummaryAsync(PureOptionalBlocks.Apply(_plan, IncludeWarmUp, IncludeCoolDown)));
    }

    [RelayCommand]
    private Task DismissAsync() => TryClaim() ? _closer.CloseAsync() : Task.CompletedTask;

    private async Task CloseThenAsync(Func<Task> action)
    {
        if (!TryClaim())
        {
            return;
        }

        await _closer.CloseAsync().ConfigureAwait(true);

        await action().ConfigureAwait(true);
    }

    // The sheet is single-use: the first tap on an action or on the empty area wins, so a double tap or a tap on the area and a button together cannot close twice or act twice.
    private bool TryClaim() => Interlocked.Exchange(ref _claimed, 1) == 0;
}
