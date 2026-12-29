using Ccw.Foundation.Logging.Abstractions;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services;
using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Navigation;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Workouts;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;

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
    private readonly string _defaultTitle;

    private string _givenSubtitle;
    private WorkoutPlan _plan;
    private readonly WorkoutLaunchService _launcher;
    private readonly IAppNavigationService _navigation;
    private readonly UserPreferencesService _preferences;
    private readonly WorkoutTexts _texts;
    private readonly PopupCloser _closer;
    private readonly IAppLogger _logger;

    private Task _saving = Task.CompletedTask;
    private Task _generation = Task.CompletedTask;
    private readonly Func<Task<WorkoutPlan>>? _randomPlanFactory;
    private int _generationVersion;
    private int _claimed;
    private bool _selectionReady;
    private bool _planReady = true;

    [ObservableProperty]
    private string subtitle;

    [ObservableProperty]
    private bool includeWarmUp;

    [ObservableProperty]
    private bool includeCoolDown;

    [ObservableProperty]
    private WorkoutChoice? selectedWorkout;

    [ObservableProperty]
    private bool hasWorkoutChoices;

    [ObservableProperty]
    private bool isGenerating;

    [ObservableProperty]
    private bool hasGenerationFailed;

    /// <summary>Choices shown in the Home workout chooser. Other sheet callers leave this empty.</summary>
    public ObservableCollection<WorkoutChoice> WorkoutChoices { get; } = [];

    /// <summary>Whether the selected plan is ready for an action.</summary>
    public bool CanUseActions => !IsGenerating && !HasGenerationFailed;
    /// <summary>Completion of the latest random-plan generation.</summary>
    public Task SelectionGeneration => _generation;

    partial void OnIsGeneratingChanged(bool value) => OnPropertyChanged(nameof(CanUseActions));

    partial void OnHasGenerationFailedChanged(bool value) => OnPropertyChanged(nameof(CanUseActions));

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
        IAppLogger logger,
        IReadOnlyList<WorkoutChoice>? workoutChoices = null,
        Func<Task<WorkoutPlan>>? randomPlanFactory = null)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(choice);
        _defaultTitle = title;
        _givenSubtitle = subtitle;
        _plan = plan;
        _launcher = launcher;
        _navigation = navigation;
        _preferences = preferences;
        _texts = texts;
        _closer = closer;
        _logger = logger;
        _randomPlanFactory = randomPlanFactory;
        includeWarmUp = choice.IncludeWarmUp;
        includeCoolDown = choice.IncludeCoolDown;
        this.subtitle = SubtitleForChoice();
        if (workoutChoices is { Count: > 0 })
        {
            foreach (var workoutChoice in workoutChoices)
            {
                WorkoutChoices.Add(workoutChoice);
            }

            HasWorkoutChoices = true;
            SelectedWorkout = WorkoutChoices.FirstOrDefault(item => item.Plan.Id == plan.Id) ?? WorkoutChoices[0];
            _selectionReady = true;
        }
    }

    /// <summary>The localized workout title.</summary>
    public string Title => SelectedWorkout?.Title ?? _defaultTitle;

    /// <summary>Whether this workout has a warm-up that can be switched off.</summary>
    public bool HasWarmUp => _planReady && _plan.WarmUp is not null;

    /// <summary>Whether this workout has a cool-down that can be switched off.</summary>
    public bool HasCoolDown => _planReady && _plan.CoolDown is not null;

    partial void OnIncludeWarmUpChanged(bool value) => ChoiceChanged();

    partial void OnIncludeCoolDownChanged(bool value) => ChoiceChanged();

    partial void OnSelectedWorkoutChanged(WorkoutChoice? value)
    {
        if (_selectionReady && value is not null)
        {
            _logger.Info(LogCategory, "UserAction: HomeWorkoutChoiceSelected");
        }

        if (value is null) return;
        HasGenerationFailed = false;
        _givenSubtitle = value.Subtitle;
        OnPropertyChanged(nameof(Title));
        if (value.IsRandom && _randomPlanFactory is not null)
        {
            SetPlanReady(false);
            Subtitle = SubtitleForChoice();
            _generation = GenerateRandomAsync(value, ++_generationVersion);
            return;
        }

        _generationVersion++;
        IsGenerating = false;
        SetPlanReady(true);
        if (ReferenceEquals(value.Plan, _plan))
        {
            Subtitle = SubtitleForChoice();
            return;
        }

        _plan = value.Plan;
        OnPropertyChanged(nameof(HasWarmUp));
        OnPropertyChanged(nameof(HasCoolDown));
        Subtitle = SubtitleForChoice();
    }

    [RelayCommand]
    private Task RetryGenerationAsync() => SelectedWorkout is { IsRandom: true } selected
        ? GenerateRandomAsync(selected, ++_generationVersion)
        : Task.CompletedTask;

    private async Task GenerateRandomAsync(WorkoutChoice selected, int version)
    {
        if (_randomPlanFactory is null) return;
        IsGenerating = true;
        HasGenerationFailed = false;
        try
        {
            var generated = await _randomPlanFactory().ConfigureAwait(true);
            if (version != _generationVersion || !ReferenceEquals(SelectedWorkout, selected)) return;
            _plan = generated;
            SetPlanReady(true);
            _givenSubtitle = _texts.ChooserSummary(generated);
            Subtitle = SubtitleForChoice();
            OnPropertyChanged(nameof(HasWarmUp));
            OnPropertyChanged(nameof(HasCoolDown));
        }
        catch (Exception exception)
        {
            if (version == _generationVersion)
            {
                SetPlanReady(false);
                HasGenerationFailed = true;
                _logger.Error(LogCategory, "Generating the selected Home workout failed.", exception);
            }
        }
        finally
        {
            if (version == _generationVersion) IsGenerating = false;
        }
    }

    private void SetPlanReady(bool value)
    {
        if (_planReady == value) return;
        _planReady = value;
        OnPropertyChanged(nameof(HasWarmUp));
        OnPropertyChanged(nameof(HasCoolDown));
    }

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

        return _givenSubtitle == _texts.SportSummary(_plan) ? _texts.SportSummary(chosen)
            : _givenSubtitle == _texts.ChooserSummary(_plan) ? _texts.ChooserSummary(chosen)
            : _givenSubtitle;
    }

    private async Task SaveAsync(Task previous, bool warmUp, bool coolDown)
    {
        await previous.ConfigureAwait(true);
        try
        {
            await _preferences.Handle(new ChangeUserPreferencesCommand(current => current.WithOptionalBlocks(warmUp, coolDown))).ConfigureAwait(true);
        }
        catch (UserDataStoreException exception)
        {
            _logger.Error(LogCategory, "The warm-up and cool-down choice could not be saved.", exception);
        }
    }

    [RelayCommand]
    private Task StartAsync()
    {
        if (IsGenerating || HasGenerationFailed) return Task.CompletedTask;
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
        if (IsGenerating || HasGenerationFailed) return Task.CompletedTask;
        _logger.Info(LogCategory, "UserAction: SheetCustomize");
        var plan = HasWorkoutChoices ? PureOptionalBlocks.Apply(_plan, IncludeWarmUp, IncludeCoolDown) : _plan;
        return CloseThenAsync(() => _navigation.NavigateToCustomizeAsync(plan));
    }

    [RelayCommand]
    private Task SummaryAsync()
    {
        if (IsGenerating || HasGenerationFailed) return Task.CompletedTask;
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

/// <summary>A localized authored workout choice for the Home sheet.</summary>
public sealed record WorkoutChoice(string Title, string Subtitle, WorkoutPlan Plan, bool IsRandom = false)
{
    /// <summary>Accessible localized label and distinguishing workout summary for a choice.</summary>
    public string AccessibleName => string.IsNullOrWhiteSpace(Subtitle) ? Title : $"{Title}, {Subtitle.Replace('\n', ' ')}";
}
