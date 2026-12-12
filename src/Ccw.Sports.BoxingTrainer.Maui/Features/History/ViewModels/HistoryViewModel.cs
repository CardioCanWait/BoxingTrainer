using Ccw.Sports.BoxingTrainer.Application.Features.History.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.History.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.History.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Favorites.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Favorites.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Favorites.Services;
using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;
using Ccw.Foundation.Logging.Abstractions;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Ccw.Sports.BoxingTrainer.Maui.Features.History.ViewModels;

/// <summary>View model of the history list: the most recent finished or ended workouts, newest first, read from <see cref="WorkoutHistoryService"/>.</summary>
public partial class HistoryViewModel(WorkoutHistoryService history, FavoriteWorkoutsService favorites, WorkoutTexts texts,
    ActiveWorkoutCoordinator execution, IAppLogger logger) : ObservableObject
{
    private const string LogCategory = "History";
    [ObservableProperty]
    private IReadOnlyList<HistoryRow> rows = [];

    [ObservableProperty]
    private bool isEmpty;

    [ObservableProperty]
    private bool hasFailed;

    [ObservableProperty]
    private bool hasFavoriteFailed;

    [RelayCommand]
    private async Task LoadAsync()
    {
        HasFailed = false;
        HasFavoriteFailed = false;
        try
        {
            try
            {
                var checkpoint = await execution.PendingCheckpointAsync(CancellationToken.None);
                await history.Handle(new ReconcileProvisionalWorkoutHistoryCommand(checkpoint, execution.ActiveHistoryEntryId), CancellationToken.None);
            }
            catch (UserDataStoreException exception)
            {
                logger.Error(LogCategory, "Workout recovery could not be checked before loading history; showing finalized entries only.", exception);
            }

            var entries = await history.Handle(new GetWorkoutHistoryQuery(), CancellationToken.None);
            IReadOnlyList<FavoriteWorkout> saved;
            try
            {
                saved = await favorites.Handle(new GetFavoriteWorkoutsQuery(), CancellationToken.None);
            }
            catch (Exception exception)
            {
                logger.Error(LogCategory, "Loading favorites for history failed.", exception);
                saved = [];
                HasFavoriteFailed = true;
            }

            Rows = texts.CreateHistoryRows(entries, saved);
        }
        catch (Exception exception)
        {
            logger.Error(LogCategory, "Loading the workout history failed.", exception);
            Rows = [];
            HasFailed = true;
        }

        IsEmpty = !HasFailed && Rows.Count == 0;
    }

    [RelayCommand]
    private async Task ToggleFavoriteAsync(HistoryRow? row)
    {
        if (row?.Plan is not { } plan || row.IsFavoriteChanging) return;
        row.IsFavoriteChanging = true;
        try
        {
            if (row.FavoriteId is { } id)
            {
                await favorites.Handle(new RemoveFavoriteWorkoutCommand(id), CancellationToken.None);
                UpdateFavoriteForMatchingRows(plan, null);
            }
            else
            {
                var saved = await favorites.Handle(new SaveFavoriteWorkoutCommand(plan), CancellationToken.None);
                if (saved.Plan != plan)
                {
                    throw new InvalidOperationException("The favorite store returned a different plan snapshot.");
                }

                UpdateFavoriteForMatchingRows(plan, saved.Id);
            }

            HasFavoriteFailed = false;
        }
        catch (Exception exception)
        {
            logger.Error(LogCategory, "Changing the history favorite failed.", exception);
            HasFavoriteFailed = true;
        }
        finally
        {
            row.IsFavoriteChanging = false;
        }
    }

    private void UpdateFavoriteForMatchingRows(WorkoutPlan plan, string? favoriteId)
    {
        foreach (var matchingRow in Rows.Where(candidate => candidate.Plan == plan))
        {
            matchingRow.FavoriteId = favoriteId;
        }
    }
}
