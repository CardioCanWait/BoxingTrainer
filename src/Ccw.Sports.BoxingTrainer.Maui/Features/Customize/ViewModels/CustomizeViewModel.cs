using System.Globalization;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Execution;
using Ccw.Sports.BoxingTrainer.Application.Features.Customization.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Customization.Services;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Customization;
using Ccw.Foundation.Logging.Abstractions;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Navigation;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Ccw.Sports.BoxingTrainer.Maui.Features.Customize.ViewModels;

/// <summary>
/// View model of the optional customization screen: one page with round length, round count, rest, the focus, equipment mode and the technique families to
/// include in the workout. Inclusion choices are translated to workout restrictions by <see cref="PureCustomWorkoutRequest"/>, then turned into a plan by <see cref="CustomWorkoutService"/>
/// and started through <see cref="WorkoutLaunchService"/>; there are no steps, and every control has a sensible default taken from the user's preferences, or, when the screen was opened
/// from a tapped workout through <see cref="WorkoutCustomizeLauncher"/>, from the shape of that workout.
/// </summary>
public partial class CustomizeViewModel(CustomWorkoutService custom, WorkoutTexts texts, WorkoutLaunchService launcher, WorkoutCustomizeLauncher customizeLauncher, IAppNavigationService navigation, IAppLogger logger) : ObservableObject
{
    private const string LogCategory = "Customize";

    private CustomWorkoutOptions? _defaults;
    private WorkoutPlan? _seed;
    private bool _seedTaken;

    [ObservableProperty]
    private IReadOnlyList<string> objectiveNames = [];

    [ObservableProperty]
    private int objectiveIndex;

    [ObservableProperty]
    private bool isHeavyBag = true;

    [ObservableProperty]
    private double rounds = 4;

    [ObservableProperty]
    private double roundSeconds = 180;

    [ObservableProperty]
    private double restSeconds = 60;

    [ObservableProperty]
    private bool includeKicks = true;

    [ObservableProperty]
    private bool includeKnees = true;

    [ObservableProperty]
    private bool includeElbows = true;

    [ObservableProperty]
    private bool includeDefense = true;

    [ObservableProperty]
    private string roundsText = string.Empty;

    [ObservableProperty]
    private string roundLengthText = string.Empty;

    [ObservableProperty]
    private string restText = string.Empty;

    [ObservableProperty]
    private string roundsValueText = string.Empty;

    [ObservableProperty]
    private string roundLengthValueText = string.Empty;

    [ObservableProperty]
    private string restValueText = string.Empty;

    [ObservableProperty]
    private string summaryText = string.Empty;

    [ObservableProperty]
    private bool hasFailed;

    [RelayCommand]
    private async Task LoadAsync()
    {
        if (!_seedTaken)
        {
            _seed = customizeLauncher.Take();
            _seedTaken = true;
        }

        try
        {
            _defaults = _seed is null
                ? await custom.Handle(new GetCustomWorkoutDefaultsQuery(), CancellationToken.None)
                : await custom.Handle(new GetCustomWorkoutForPlanQuery(_seed), CancellationToken.None);
        }
        catch (Exception exception)
        {
            logger.Error(LogCategory, "Loading the customization defaults failed.", exception);
            _defaults = PureCustomWorkoutRequest.Defaults(CombatSport.Boxing, TrainingMode.HeavyBag, []);
        }

        ObjectiveNames = texts.ObjectiveNames(PureCustomWorkoutRequest.Objectives);
        ObjectiveIndex = PureCustomWorkoutRequest.Objectives.ToList().IndexOf(_defaults.Objective);
        IsHeavyBag = _defaults.TrainingMode == TrainingMode.HeavyBag;
        Rounds = _defaults.RoundCount;
        RoundSeconds = _defaults.RoundDuration.TotalSeconds;
        RestSeconds = _defaults.Rest.TotalSeconds;
        IncludeKicks = !_defaults.Restrictions.Contains(RestrictableCategory.Kicks);
        IncludeKnees = !_defaults.Restrictions.Contains(RestrictableCategory.Knees);
        IncludeElbows = !_defaults.Restrictions.Contains(RestrictableCategory.Elbows);
        IncludeDefense = !_defaults.Restrictions.Contains(RestrictableCategory.Defense);
        HasFailed = false;
        Refresh();
    }

    [RelayCommand]
    private async Task StartAsync()
    {
        if (_defaults is null)
        {
            return;
        }

        logger.Info(LogCategory, "UserAction: StartCustomWorkout");
        HasFailed = false;
        try
        {
            var plan = await custom.Handle(new PlanCustomWorkoutQuery(CurrentOptions()), CancellationToken.None);
            await launcher.StartAsync(plan);
        }
        catch (DomainValidationException exception)
        {
            logger.Error(LogCategory, "The chosen customization cannot be planned.", exception);
            HasFailed = true;
        }
    }

    /// <summary>Smallest number of rounds, as the double a slider needs.</summary>
    public double RoundsMinimum => PureCustomWorkoutRequest.MinRounds;

    /// <summary>Largest number of rounds, as the double a slider needs.</summary>
    public double RoundsMaximum => PureCustomWorkoutRequest.MaxRounds;

    /// <summary>Shortest round length in seconds, as the double a slider needs.</summary>
    public double RoundSecondsMinimum => PureCustomWorkoutRequest.MinRoundSeconds;

    /// <summary>Longest round length in seconds, as the double a slider needs.</summary>
    public double RoundSecondsMaximum => PureCustomWorkoutRequest.MaxRoundSeconds;

    /// <summary>Shortest rest in seconds, as the double a slider needs.</summary>
    public double RestSecondsMinimum => PureCustomWorkoutRequest.MinRestSeconds;

    /// <summary>Longest rest in seconds, as the double a slider needs.</summary>
    public double RestSecondsMaximum => PureCustomWorkoutRequest.MaxRestSeconds;

    [RelayCommand]
    private Task EditRoundsAsync() => EditValueAsync(
        AppResources.CustomizeRoundsLabel,
        PureCustomWorkoutRequest.MinRounds.ToString(CultureInfo.CurrentUICulture),
        PureCustomWorkoutRequest.MaxRounds.ToString(CultureInfo.CurrentUICulture),
        PureCustomWorkoutRequest.RoundCountStep.ToString(CultureInfo.CurrentUICulture),
        RoundsValueText,
        PureCustomValueInput.ParseWholeNumber,
        value => Rounds = value);

    [RelayCommand]
    private Task EditRoundLengthAsync() => EditValueAsync(
        AppResources.CustomizeRoundLengthLabel,
        Clock(PureCustomWorkoutRequest.MinRoundSeconds),
        Clock(PureCustomWorkoutRequest.MaxRoundSeconds),
        Clock(PureCustomWorkoutRequest.RoundStepSeconds),
        RoundLengthValueText,
        PureCustomValueInput.ParseDurationSeconds,
        value => RoundSeconds = value);

    [RelayCommand]
    private Task EditRestAsync() => EditValueAsync(
        AppResources.CustomizeRestLabel,
        Clock(PureCustomWorkoutRequest.MinRestSeconds),
        Clock(PureCustomWorkoutRequest.MaxRestSeconds),
        Clock(PureCustomWorkoutRequest.RestStepSeconds),
        RestValueText,
        PureCustomValueInput.ParseDurationSeconds,
        value => RestSeconds = value);

    /// <summary>
    /// Lets the user type an exact value: asks until the text is a value or the dialog is cancelled; a parsed value is applied through the same property the slider uses, so it is clamped and snapped to the slider grid.
    /// </summary>
    private async Task EditValueAsync(string title, string min, string max, string step, string current, Func<string?, int?> parse, Action<int> apply)
    {
        logger.Info(LogCategory, "UserAction: EditValue");
        var text = current;
        while (true)
        {
            var entered = await navigation.PromptTextAsync(title, texts.EditHint(min, max, step), AppResources.CustomizeEditAccept, AppResources.CancelButton, text);
            if (entered is null)
            {
                return;
            }

            if (parse(entered) is { } value)
            {
                apply(value);
                return;
            }

            text = entered;
            await navigation.ShowMessageAsync(title, texts.EditInvalid(min, max), AppResources.CustomizeEditAccept);
        }
    }

    private static string Clock(int seconds) => PureActiveWorkoutDisplay.FormatClock(TimeSpan.FromSeconds(seconds));

    partial void OnRoundsChanged(double value) => SnapOrRefresh(value, PureCustomWorkoutRequest.MinRounds, PureCustomWorkoutRequest.MaxRounds, PureCustomWorkoutRequest.RoundCountStep, snapped => Rounds = snapped);

    partial void OnRoundSecondsChanged(double value) => SnapOrRefresh(value, PureCustomWorkoutRequest.MinRoundSeconds, PureCustomWorkoutRequest.MaxRoundSeconds, PureCustomWorkoutRequest.RoundStepSeconds, snapped => RoundSeconds = snapped);

    partial void OnRestSecondsChanged(double value) => SnapOrRefresh(value, PureCustomWorkoutRequest.MinRestSeconds, PureCustomWorkoutRequest.MaxRestSeconds, PureCustomWorkoutRequest.RestStepSeconds, snapped => RestSeconds = snapped);

    /// <summary>Moves a slider value onto its grid (which re-enters through the changed handler); refreshes the texts once the value is already on the grid.</summary>
    private void SnapOrRefresh(double value, int min, int max, int step, Action<int> assign)
    {
        var snapped = PureCustomWorkoutRequest.Snap(value, min, max, step);
        if (Math.Abs(snapped - value) > double.Epsilon)
        {
            assign(snapped);
            return;
        }

        Refresh();
    }

    private CustomWorkoutOptions CurrentOptions() => PureCustomWorkoutRequest.Compose(
        _defaults ?? PureCustomWorkoutRequest.Defaults(CombatSport.Boxing, TrainingMode.HeavyBag, []),
        ObjectiveIndex, !IsHeavyBag, Rounds, RoundSeconds, RestSeconds, IncludeKicks, IncludeKnees, IncludeElbows, IncludeDefense);

    private void Refresh()
    {
        var options = CurrentOptions();
        RoundsText = texts.RoundsLabel(options.RoundCount);
        RoundLengthValueText = PureActiveWorkoutDisplay.FormatClock(options.RoundDuration);
        RoundLengthText = texts.RoundLengthLabel(RoundLengthValueText);
        RestText = texts.RestLabel((int)options.Rest.TotalSeconds);
        RoundsValueText = options.RoundCount.ToString(System.Globalization.CultureInfo.CurrentUICulture);
        RestValueText = PureActiveWorkoutDisplay.FormatClock(options.Rest);
        SummaryText = texts.Summary(options.RoundCount, PureCustomWorkoutRequest.TotalMinutes(options));
    }
}
