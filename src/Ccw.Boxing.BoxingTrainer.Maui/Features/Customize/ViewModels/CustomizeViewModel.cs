using Ccw.Boxing.BoxingTrainer.Application.Features.Customization.Queries;
using Ccw.Boxing.BoxingTrainer.Application.Features.Customization.Services;
using Ccw.Boxing.BoxingTrainer.Domain.Workouts;
using Ccw.Boxing.BoxingTrainer.Maui.UiServices.Workout;
using Ccw.Boxing.BoxingTrainer.Primitives.Features.Customization;
using Ccw.Foundation.Logging.Abstractions;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Ccw.Boxing.BoxingTrainer.Maui.Features.Customize.ViewModels;

/// <summary>
/// View model of the optional customization screen: one page with round length, round count, rest, the focus, equipment mode and the technique families to
/// leave out. The choices are turned into a plan by <see cref="CustomWorkoutService"/> and started through <see cref="WorkoutLaunchService"/>; there are no
/// steps, every control has a sensible default taken from the user's preferences.
/// </summary>
public partial class CustomizeViewModel(CustomWorkoutService custom, WorkoutTexts texts, WorkoutLaunchService launcher, IAppLogger logger) : ObservableObject
{
    private const string LogCategory = "Customize";

    private CustomWorkoutOptions? _defaults;

    [ObservableProperty]
    private IReadOnlyList<string> objectiveNames = [];

    [ObservableProperty]
    private int objectiveIndex;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsShadowboxing))]
    private bool isHeavyBag = true;

    [ObservableProperty]
    private double rounds = 4;

    [ObservableProperty]
    private double roundMinutes = 3;

    [ObservableProperty]
    private double restSeconds = 60;

    [ObservableProperty]
    private bool skipKicks;

    [ObservableProperty]
    private bool skipKnees;

    [ObservableProperty]
    private bool skipElbows;

    [ObservableProperty]
    private bool skipDefense;

    [ObservableProperty]
    private string roundsText = string.Empty;

    [ObservableProperty]
    private string roundLengthText = string.Empty;

    [ObservableProperty]
    private string restText = string.Empty;

    [ObservableProperty]
    private string roundsTitleText = string.Empty;

    [ObservableProperty]
    private string roundLengthTitleText = string.Empty;

    [ObservableProperty]
    private string restTitleText = string.Empty;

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

    /// <summary>Whether the equipment mode is shadowboxing, the opposite of heavy bag.</summary>
    public bool IsShadowboxing => !IsHeavyBag;

    [RelayCommand]
    private async Task LoadAsync()
    {
        try
        {
            _defaults = await custom.Handle(new GetCustomWorkoutDefaultsQuery(), CancellationToken.None);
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
        RoundMinutes = _defaults.RoundDuration.TotalMinutes;
        RestSeconds = _defaults.Rest.TotalSeconds;
        HasFailed = false;
        Refresh();
    }

    [RelayCommand]
    private void ToggleSkip(string family)
    {
        switch (family)
        {
            case "Kicks":
                SkipKicks = !SkipKicks;
                break;
            case "Knees":
                SkipKnees = !SkipKnees;
                break;
            case "Elbows":
                SkipElbows = !SkipElbows;
                break;
            case "Defense":
                SkipDefense = !SkipDefense;
                break;
        }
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

    partial void OnRoundsChanged(double value) => Refresh();

    partial void OnRoundMinutesChanged(double value) => Refresh();

    partial void OnRestSecondsChanged(double value) => Refresh();

    private CustomWorkoutOptions CurrentOptions() => PureCustomWorkoutRequest.Compose(
        _defaults ?? PureCustomWorkoutRequest.Defaults(CombatSport.Boxing, TrainingMode.HeavyBag, []),
        ObjectiveIndex, !IsHeavyBag, Rounds, RoundMinutes, RestSeconds, SkipKicks, SkipKnees, SkipElbows, SkipDefense);

    private void Refresh()
    {
        var options = CurrentOptions();
        RoundsText = texts.RoundsLabel(options.RoundCount);
        RoundLengthText = texts.RoundLengthLabel((int)options.RoundDuration.TotalMinutes);
        RestText = texts.RestLabel((int)options.Rest.TotalSeconds);
        RoundsTitleText = ExtractLabelPrefix(RoundsText);
        RoundLengthTitleText = ExtractLabelPrefix(RoundLengthText);
        RestTitleText = ExtractLabelPrefix(RestText);
        RoundsValueText = options.RoundCount.ToString(System.Globalization.CultureInfo.CurrentUICulture);
        RoundLengthValueText = $"{(int)options.RoundDuration.TotalMinutes}:00";
        var totalRestSeconds = (int)options.Rest.TotalSeconds;
        RestValueText = $"{totalRestSeconds / 60}:{totalRestSeconds % 60:00}";
        SummaryText = texts.Summary(options.RoundCount, PureCustomWorkoutRequest.TotalMinutes(options));
    }

    private static string ExtractLabelPrefix(string formattedLabel)
    {
        var colonIndex = formattedLabel.IndexOfAny([':', '：']);
        return colonIndex > 0 ? formattedLabel[..colonIndex].Trim() : formattedLabel;
    }
}
