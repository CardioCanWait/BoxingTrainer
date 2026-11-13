using Ccw.Boxing.BoxingTrainer.Application.Features.History.Queries;
using Ccw.Boxing.BoxingTrainer.Application.Features.History.Services;
using Ccw.Boxing.BoxingTrainer.Maui.UiServices.Workout;
using Ccw.Foundation.Logging.Abstractions;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Ccw.Boxing.BoxingTrainer.Maui.Features.History.ViewModels;

/// <summary>View model of the history list: the most recent finished or ended workouts, newest first, read from <see cref="WorkoutHistoryService"/>.</summary>
public partial class HistoryViewModel(WorkoutHistoryService history, WorkoutTexts texts, IAppLogger logger) : ObservableObject
{
    private const string LogCategory = "History";
    private const int MaxEntries = 100;

    [ObservableProperty]
    private IReadOnlyList<HistoryRow> rows = [];

    [ObservableProperty]
    private bool isEmpty;

    [ObservableProperty]
    private bool hasFailed;

    [RelayCommand]
    private async Task LoadAsync()
    {
        HasFailed = false;
        try
        {
            Rows = texts.CreateHistoryRows(await history.Handle(new GetWorkoutHistoryQuery(MaxEntries), CancellationToken.None));
        }
        catch (Exception exception)
        {
            logger.Error(LogCategory, "Loading the workout history failed.", exception);
            Rows = [];
            HasFailed = true;
        }

        IsEmpty = !HasFailed && Rows.Count == 0;
    }
}
