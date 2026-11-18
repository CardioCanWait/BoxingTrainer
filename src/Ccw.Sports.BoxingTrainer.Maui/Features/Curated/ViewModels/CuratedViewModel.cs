using Ccw.Sports.BoxingTrainer.Application.Features.CuratedCatalog.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.CuratedCatalog.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Favorites.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Favorites.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Favorites.Services;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;
using Ccw.Foundation.Logging.Abstractions;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Ccw.Sports.BoxingTrainer.Maui.Features.Curated.ViewModels;

/// <summary>
/// View model of the curated workouts list: shows the workouts cached from the curated catalog (offline once downloaded), lets the user star one to save it
/// as a favorite or unstar it, and opens the shared Start Workout pop-up for the chosen one when it is tapped.
/// </summary>
public partial class CuratedViewModel(
    CuratedCatalogService curated,
    FavoriteWorkoutsService favorites,
    WorkoutTexts texts,
    StartWorkoutSheetService sheet,
    IAppLogger logger) : ObservableObject
{
    private const string LogCategory = "Curated";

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
            var workouts = await curated.Handle(new GetCuratedWorkoutsQuery(), CancellationToken.None);
            var saved = await favorites.Handle(new GetFavoriteWorkoutsQuery(), CancellationToken.None);
            Rows = texts.CreateRows(workouts.Select(w => w.Plan), saved);
        }
        catch (Exception exception)
        {
            logger.Error(LogCategory, "Loading curated workouts failed.", exception);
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

        logger.Info(LogCategory, "UserAction: OpenCurated");
        await sheet.ShowAsync(row.Title, row.Subtitle, row.Plan);
    }

    [RelayCommand]
    private async Task ToggleFavoriteAsync(WorkoutRow? row)
    {
        if (row is null)
        {
            return;
        }

        try
        {
            if (row.FavoriteId is { } id)
            {
                await favorites.Handle(new RemoveFavoriteWorkoutCommand(id), CancellationToken.None);
                row.FavoriteId = null;
            }
            else
            {
                var saved = await favorites.Handle(new SaveFavoriteWorkoutCommand(row.Plan), CancellationToken.None);
                row.FavoriteId = saved.Id;
            }
        }
        catch (Exception exception)
        {
            logger.Error(LogCategory, "Changing the favorite failed.", exception);
        }
    }
}
