using Ccw.Sports.BoxingTrainer.Application.Features.Favorites.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Favorites.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Favorites.Services;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;
using Ccw.Foundation.Logging.Abstractions;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Ccw.Sports.BoxingTrainer.Maui.Features.Favorites.ViewModels;

/// <summary>View model of the favorites list: shows the workouts the user saved, opens the shared Start Workout pop-up for one when tapped and removes one on request.</summary>
public partial class FavoritesViewModel(
    FavoriteWorkoutsService favorites,
    WorkoutTexts texts,
    StartWorkoutSheetService sheet,
    IAppLogger logger) : ObservableObject
{
    private const string LogCategory = "Favorites";

    [ObservableProperty]
    private IReadOnlyList<WorkoutRow> rows = [];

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
            Rows = texts.CreateFavoriteRows(await favorites.Handle(new GetFavoriteWorkoutsQuery(), CancellationToken.None));
        }
        catch (Exception exception)
        {
            logger.Error(LogCategory, "Loading favorites failed.", exception);
            Rows = [];
            HasFailed = true;
        }

        IsEmpty = !HasFailed && Rows.Count == 0;
    }

    [RelayCommand]
    private async Task OpenAsync(WorkoutRow? row)
    {
        if (row is null)
        {
            return;
        }

        logger.Info(LogCategory, "UserAction: OpenFavorite");
        await sheet.ShowSavedAsync(row.Title, row.Subtitle, row.Plan);
    }

    [RelayCommand]
    private async Task RemoveAsync(WorkoutRow? row)
    {
        if (row?.FavoriteId is not { } id)
        {
            return;
        }

        try
        {
            await favorites.Handle(new RemoveFavoriteWorkoutCommand(id), CancellationToken.None);
        }
        catch (Exception exception)
        {
            logger.Error(LogCategory, "Removing the favorite failed.", exception);
        }

        await LoadAsync();
    }
}
