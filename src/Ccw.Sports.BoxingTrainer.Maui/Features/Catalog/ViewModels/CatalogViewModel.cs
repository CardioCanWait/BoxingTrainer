using Ccw.Sports.BoxingTrainer.Application.Features.Catalog.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Catalog.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Catalog.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.CuratedCatalog.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.CuratedCatalog.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Favorites.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Favorites.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Favorites.Services;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Catalog;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;
using Ccw.Foundation.Logging.Abstractions;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Ccw.Sports.BoxingTrainer.Maui.Features.Catalog.ViewModels;

/// <summary>Loads authored workouts by sport and shared focus, saves favorites, and generates a new plan using that focus's defaults.</summary>
public partial class CatalogViewModel(
    WorkoutCatalogService catalog,
    CuratedBrowseService curated,
    FavoriteWorkoutsService favorites,
    WorkoutTexts texts,
    StartWorkoutSheetService sheet,
    IAppLogger logger) : ObservableObject
{
    private const string LogCategory = "Workouts";
    private CombatSport _savedSport;
    private CombatSport _pickedSport;
    private Task _saving = Task.CompletedTask;
    private int _picks;

    [ObservableProperty] private IReadOnlyList<WorkoutFocusSection> sections = [];
    [ObservableProperty] private IReadOnlyList<SportOption> sportOptions = [];
    [ObservableProperty] private bool hasSportChoice;
    [ObservableProperty] private bool hasFailed;
    [ObservableProperty] private bool hasSaveFailed;

    [RelayCommand]
    private async Task LoadAsync()
    {
        HasFailed = false;
        HasSaveFailed = false;
        try
        {
            var groups = catalog.Handle(new GetTemplateCatalogQuery());
            var browse = await curated.Handle(new GetCuratedBrowseQuery(false), CancellationToken.None);
            var saved = await favorites.Handle(new GetFavoriteWorkoutsQuery(), CancellationToken.None);
            TemplateSports sports;
            int seen;
            do
            {
                seen = _picks;
                await _saving;
                sports = await catalog.Handle(new GetTemplateSportsQuery(), CancellationToken.None);
            }
            while (seen != _picks);

            _savedSport = _pickedSport = sports.Selected;
            SportOptions = texts.CreateSportOptions(sports.Sports, sport => sport == sports.Selected);
            HasSportChoice = sports.Sports.Count > 1;
            var plans = browse.Workouts.Select(workout => workout.Plan).Where(plan => plan.Sport == sports.Selected).ToArray();
            Sections = [.. groups.SelectMany(group => group.Take(1).Select(recipe => new WorkoutFocusSection(
                recipe.Objective,
                texts.ObjectiveName(recipe.Objective),
                texts.FocusDescription(recipe.Objective),
                recipe.Id,
                texts.CreateRows(plans.Where(plan => plan.Objective == recipe.Objective), saved))))];
        }
        catch (Exception exception)
        {
            logger.Error(LogCategory, "Loading workouts failed.", exception);
            Sections = [];
            HasSportChoice = false;
            HasFailed = true;
        }
    }

    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task SelectSportAsync(SportOption? option)
    {
        if (option is null || option.Sport == _pickedSport) return;
        _pickedSport = option.Sport;
        foreach (var offered in SportOptions) offered.IsSelected = offered.Sport == option.Sport;
        _picks++;
        _saving = SaveSportAsync(_saving, option.Sport);
        await _saving;
        if (!HasSaveFailed && _pickedSport == option.Sport)
        {
            await LoadAsync();
        }
    }

    private async Task SaveSportAsync(Task previous, CombatSport sport)
    {
        await previous;
        try
        {
            await catalog.Handle(new SelectTemplateSportCommand(sport), CancellationToken.None);
            _savedSport = sport;
            HasSaveFailed = false;
        }
        catch (Exception exception)
        {
            logger.Error(LogCategory, $"Picking {sport} for workouts failed.", exception);
            HasSaveFailed = true;
            if (_pickedSport == sport)
            {
                _pickedSport = _savedSport;
                foreach (var offered in SportOptions) offered.IsSelected = offered.Sport == _savedSport;
            }
        }
    }

    [RelayCommand]
    private async Task OpenWorkoutAsync(WorkoutRow? row)
    {
        if (row is null) return;
        await sheet.ShowAsync(row.Title, row.Subtitle, row.Plan);
    }

    [RelayCommand]
    private async Task ToggleFavoriteAsync(WorkoutRow? row)
    {
        if (row is null) return;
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
        catch (Exception exception) { logger.Error(LogCategory, "Changing the favorite failed.", exception); }
    }

    [RelayCommand]
    private async Task GenerateAsync(WorkoutFocusSection? section)
    {
        if (section is null) return;
        try
        {
            await _saving;
            var plan = await catalog.Handle(new PlanTemplateWorkoutQuery(section.TemplateId), CancellationToken.None);
            await sheet.ShowAsync(section.Heading, texts.SportSummary(plan), plan);
        }
        catch (Exception exception)
        {
            logger.Error(LogCategory, $"Generating {section.Objective} workout failed.", exception);
            HasFailed = true;
        }
    }
}
