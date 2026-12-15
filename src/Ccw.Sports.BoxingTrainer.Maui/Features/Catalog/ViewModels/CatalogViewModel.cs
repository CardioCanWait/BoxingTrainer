using Ccw.Sports.BoxingTrainer.Application.Features.Catalog.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Catalog.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Catalog.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.CuratedCatalog.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.CuratedCatalog.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Favorites.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Favorites.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Favorites.Services;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Catalog;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Customization;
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
    private IReadOnlyList<CombatSport> _trainingSports = [];
    private Task _saving = Task.CompletedTask;
    private int _selectionVersion;
    private int _loadVersion;

    [ObservableProperty] private IReadOnlyList<WorkoutFocusSection> sections = [];
    [ObservableProperty] private IReadOnlyList<SportOption> sportOptions = [];
    [ObservableProperty] private bool hasSportChoice;
    [ObservableProperty] private bool needsTrainingSettingsToGenerate;
    [ObservableProperty] private bool hasFailed;
    [ObservableProperty] private bool hasSaveFailed;
    [ObservableProperty] private bool hasFavoriteFailed;

    [RelayCommand]
    private async Task LoadAsync()
    {
        var loadVersion = ++_loadVersion;
        var selectionVersion = _selectionVersion;
        HasFailed = false;
        HasSaveFailed = false;
        HasFavoriteFailed = false;
        try
        {
            var templates = catalog.Handle(new GetTemplateCatalogQuery());
            await _saving;
            var sports = await catalog.Handle(new GetTemplateSportsQuery(), CancellationToken.None);
            if (loadVersion != _loadVersion || selectionVersion != _selectionVersion) return;

            _trainingSports = sports.TrainingSports;
            _savedSport = _pickedSport = sports.Selected;
            SportOptions = texts.CreateSportOptions(sports.Sports, sport => sport == sports.Selected);
            HasSportChoice = sports.Sports.Count > 1;
            NeedsTrainingSettingsToGenerate = false;
            await LoadSectionsAsync(sports.Selected, templates, loadVersion);
        }
        catch (Exception exception)
        {
            logger.Error(LogCategory, "Loading workouts failed.", exception);
            Sections = [];
            HasSportChoice = false;
            HasFailed = true;
        }
    }

    private async Task LoadSectionsAsync(CombatSport sport, IReadOnlyList<WorkoutTemplate> templates, int loadVersion)
    {
        HasFailed = false;
        Sections = CreateSections(sport, templates, [], []);
        IReadOnlyList<WorkoutPlan> plans = [];
        IReadOnlyList<FavoriteWorkout> saved = [];
        var failed = false;

        try
        {
            var browse = await curated.Handle(new GetCuratedBrowseQuery(true), CancellationToken.None);
            plans = browse.Workouts.Select(workout => workout.Plan).ToArray();
        }
        catch (Exception exception)
        {
            logger.Error(LogCategory, "Loading authored workouts failed; generation remains available.", exception);
            failed = true;
        }

        try
        {
            saved = await favorites.Handle(new GetFavoriteWorkoutsQuery(), CancellationToken.None);
        }
        catch (Exception exception)
        {
            logger.Error(LogCategory, "Loading workout favorites failed; generation remains available.", exception);
            failed = true;
        }

        if (loadVersion != _loadVersion || sport != _pickedSport) return;
        Sections = CreateSections(sport, templates, plans, saved);
        HasFailed = failed;
    }

    private IReadOnlyList<WorkoutFocusSection> CreateSections(
        CombatSport sport,
        IReadOnlyList<WorkoutTemplate> templates,
        IReadOnlyList<WorkoutPlan> plans,
        IReadOnlyList<FavoriteWorkout> saved) =>
        [.. templates.Select(recipe => new WorkoutFocusSection(
            recipe.Objective,
            texts.ObjectiveName(recipe.Objective),
            texts.FocusDescription(recipe.Objective),
            recipe.Id,
            _trainingSports.Contains(sport),
            texts.CreateRows(plans.Where(plan => plan.Sport == sport && plan.Objective == recipe.Objective), saved)))];

    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task SelectSportAsync(SportOption? option)
    {
        if (option is null || option.Sport == _pickedSport) return;
        _pickedSport = option.Sport;
        var canGenerate = _trainingSports.Contains(option.Sport);
        NeedsTrainingSettingsToGenerate = !canGenerate;
        var selectionVersion = ++_selectionVersion;
        var loadVersion = ++_loadVersion;
        HasFailed = false;
        var templates = catalog.Handle(new GetTemplateCatalogQuery());
        Sections = CreateSections(option.Sport, templates, [], []);
        logger.Info(LogCategory, $"UserAction: SelectSport {option.Sport}");
        foreach (var offered in SportOptions) offered.IsSelected = offered.Sport == option.Sport;
        if (canGenerate)
        {
            _saving = SaveSportAsync(_saving, option.Sport);
        }

        var save = _saving;
        await save;
        if (selectionVersion == _selectionVersion && (!canGenerate || !HasSaveFailed) && _pickedSport == option.Sport)
        {
            await LoadSectionsAsync(option.Sport, templates, loadVersion);
        }
        else if (selectionVersion == _selectionVersion && canGenerate && HasSaveFailed)
        {
            await LoadSectionsAsync(_savedSport, templates, loadVersion);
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
        logger.Info(LogCategory, "UserAction: OpenAuthoredWorkout");
        await sheet.ShowAsync(row.Title, row.Subtitle, row.Plan);
    }

    [RelayCommand]
    private async Task ToggleFavoriteAsync(WorkoutRow? row)
    {
        if (row is null || row.IsFavoriteChanging) return;
        row.IsFavoriteChanging = true;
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

            HasFavoriteFailed = false;
        }
        catch (Exception exception)
        {
            logger.Error(LogCategory, "Changing the favorite failed.", exception);
            HasFavoriteFailed = true;
        }
        finally
        {
            row.IsFavoriteChanging = false;
        }
    }

    [RelayCommand]
    private async Task GenerateAsync(WorkoutFocusSection? section)
    {
        if (section is null || !_trainingSports.Contains(_pickedSport)) return;
        try
        {
            await _saving;
            var plan = await catalog.Handle(new PlanTemplateWorkoutQuery(section.TemplateId, _pickedSport), CancellationToken.None);
            logger.Info(LogCategory, $"UserAction: Generate {section.Objective}");
            await sheet.ShowAsync(section.Heading, texts.SportSummary(plan), plan);
        }
        catch (Exception exception)
        {
            logger.Error(LogCategory, $"Generating {section.Objective} workout failed.", exception);
            HasFailed = true;
        }
    }
}
