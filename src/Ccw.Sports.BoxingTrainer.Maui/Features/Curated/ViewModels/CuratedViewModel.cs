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
/// View model of the curated workouts list: shows the workouts cached from the curated catalog (offline once downloaded) for the sports the user trains, or for
/// every sport while the user asks for it (that choice is not saved), through <see cref="CuratedBrowseService"/>. It lets the user star one to save it as a
/// favorite or unstar it, and opens the shared Start Workout pop-up for the chosen one when it is tapped. When loads overlap, only the latest one is shown.
/// </summary>
public partial class CuratedViewModel(
    CuratedBrowseService curated,
    FavoriteWorkoutsService favorites,
    WorkoutTexts texts,
    StartWorkoutSheetService sheet,
    IAppLogger logger) : ObservableObject
{
    private const string LogCategory = "Curated";

    private int _latestLoad;

    [ObservableProperty]
    private IReadOnlyList<WorkoutRow> rows = [];

    [ObservableProperty]
    private bool isEmpty;

    [ObservableProperty]
    private bool hasFailed;

    [ObservableProperty]
    private bool showAllSports;

    [ObservableProperty]
    private bool hasOtherSports;

    [ObservableProperty]
    private string emptyText = string.Empty;

    [RelayCommand]
    private async Task LoadAsync()
    {
        var load = ++_latestLoad;
        HasFailed = false;
        try
        {
            var browse = await curated.Handle(new GetCuratedBrowseQuery(ShowAllSports), CancellationToken.None);
            var saved = await favorites.Handle(new GetFavoriteWorkoutsQuery(), CancellationToken.None);
            if (load != _latestLoad)
            {
                return;
            }

            Rows = texts.CreateRows(browse.Workouts.Select(w => w.Plan), saved);
            HasOtherSports = browse.HasOtherSports;
            EmptyText = browse.HasOtherSports ? AppResources.CuratedEmptyForSports : AppResources.CuratedEmpty;
        }
        catch (Exception exception)
        {
            logger.Error(LogCategory, "Loading curated workouts failed.", exception);
            if (load != _latestLoad)
            {
                return;
            }

            Rows = [];
            HasFailed = true;
        }

        IsEmpty = !HasFailed && Rows.Count == 0;
    }

    partial void OnShowAllSportsChanged(bool value)
    {
        logger.Info(LogCategory, $"UserAction: ShowAllSports {value}");
        LoadCommand.Execute(null);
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
