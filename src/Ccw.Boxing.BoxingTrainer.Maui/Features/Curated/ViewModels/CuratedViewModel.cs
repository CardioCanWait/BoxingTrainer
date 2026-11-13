using Ccw.Boxing.BoxingTrainer.Application.Features.CuratedCatalog.Queries;
using Ccw.Boxing.BoxingTrainer.Application.Features.CuratedCatalog.Services;
using Ccw.Boxing.BoxingTrainer.Application.Features.Favorites.Commands;
using Ccw.Boxing.BoxingTrainer.Application.Features.Favorites.Queries;
using Ccw.Boxing.BoxingTrainer.Application.Features.Favorites.Services;
using Ccw.Boxing.BoxingTrainer.Maui.UiServices.Workout;
using Ccw.Foundation.Logging.Abstractions;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Ccw.Boxing.BoxingTrainer.Maui.Features.Curated.ViewModels;

/// <summary>
/// View model of the curated workouts list: shows the workouts cached from the curated catalog (offline once downloaded), lets the user star one to save it
/// as a favorite or unstar it, and starts the chosen one with a single tap.
/// </summary>
public partial class CuratedViewModel(
    CuratedCatalogService curated,
    FavoriteWorkoutsLookupService favoriteLookup,
    FavoriteWorkoutsService favorites,
    WorkoutTexts texts,
    WorkoutLaunchService launcher,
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
            var saved = await favoriteLookup.Handle(new GetFavoriteWorkoutsQuery(), CancellationToken.None);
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
    private async Task StartAsync(WorkoutRow? row)
    {
        if (row is null)
        {
            return;
        }

        logger.Info(LogCategory, "UserAction: StartCurated");
        await launcher.StartAsync(row.Plan);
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
