using Ccw.Boxing.BoxingTrainer.Application.Features.Favorites.Commands;
using Ccw.Boxing.BoxingTrainer.Application.Features.Favorites.Queries;
using Ccw.Boxing.BoxingTrainer.Application.Features.Favorites.Services;
using Ccw.Boxing.BoxingTrainer.Maui.UiServices.Workout;
using Ccw.Foundation.Logging.Abstractions;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Ccw.Boxing.BoxingTrainer.Maui.Features.Favorites.ViewModels;

/// <summary>View model of the favorites list: shows the workouts the user saved, starts one with a single tap and removes one on request.</summary>
public partial class FavoritesViewModel(
    FavoriteWorkoutsLookupService lookup,
    FavoriteWorkoutsService favorites,
    WorkoutTexts texts,
    WorkoutLaunchService launcher,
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
            Rows = texts.CreateFavoriteRows(await lookup.Handle(new GetFavoriteWorkoutsQuery(), CancellationToken.None));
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
    private async Task StartAsync(WorkoutRow? row)
    {
        if (row is null)
        {
            return;
        }

        logger.Info(LogCategory, "UserAction: StartFavorite");
        await launcher.StartAsync(row.Plan);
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
