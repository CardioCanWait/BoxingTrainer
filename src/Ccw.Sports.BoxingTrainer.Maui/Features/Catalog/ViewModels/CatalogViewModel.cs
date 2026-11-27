using Ccw.Sports.BoxingTrainer.Application.Features.Catalog.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Catalog.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Catalog.Services;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Catalog;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;
using Ccw.Foundation.Logging.Abstractions;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Ccw.Sports.BoxingTrainer.Maui.Features.Catalog.ViewModels;

/// <summary>
/// View model of the template catalog: lists the ready-made workouts grouped by training objective and opens the shared Start Workout pop-up for the chosen one,
/// planned on the equipment mode from the user's preferences through <see cref="WorkoutCatalogService"/>. Someone who trains several sports also gets a switch
/// that picks the sport templates are planned for; the pick is saved. Picks are saved one after another, the latest one wins, and a template is planned only
/// after they are stored, so the workout always matches the switch.
/// </summary>
public partial class CatalogViewModel(WorkoutCatalogService catalog, WorkoutTexts texts, StartWorkoutSheetService sheet, IAppLogger logger) : ObservableObject
{
    private const string LogCategory = "Catalog";

    private CombatSport _savedSport;
    private CombatSport _pickedSport;
    private Task _saving = Task.CompletedTask;
    private int _picks;

    [ObservableProperty]
    private IReadOnlyList<TemplateSection> sections = [];

    [ObservableProperty]
    private IReadOnlyList<SportOption> sportOptions = [];

    [ObservableProperty]
    private bool hasSportChoice;

    [ObservableProperty]
    private bool hasFailed;

    [ObservableProperty]
    private bool hasSaveFailed;

    [RelayCommand]
    private async Task LoadAsync()
    {
        HasFailed = false;
        HasSaveFailed = false;
        Sections = texts.CreateTemplateSections(catalog.Handle(new GetTemplateCatalogQuery()));
        try
        {
            TemplateSports sports;
            int seen;
            do
            {
                // A pick made while the sports are read would be overwritten by the older answer, so they are read again.
                seen = _picks;
                await _saving;
                sports = await catalog.Handle(new GetTemplateSportsQuery(), CancellationToken.None);
            }
            while (seen != _picks);

            _savedSport = _pickedSport = sports.Selected;
            SportOptions = texts.CreateSportOptions(sports.Sports, sport => sport == sports.Selected);
            HasSportChoice = sports.Sports.Count > 1;
        }
        catch (Exception exception)
        {
            logger.Error(LogCategory, "Loading the sports of the templates failed.", exception);
            HasSportChoice = false;
            HasFailed = true;
        }
    }

    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task SelectSportAsync(SportOption? option)
    {
        if (option is null || option.Sport == _pickedSport)
        {
            return Task.CompletedTask;
        }

        logger.Info(LogCategory, $"UserAction: SelectTemplateSport {option.Sport}");
        _pickedSport = option.Sport;
        ShowSelection(option.Sport);
        _picks++;
        _saving = SaveSportAsync(_saving, option.Sport);
        return _saving;
    }

    /// <summary>Stores a pick once the previous one is done; a failed latest pick puts the switch back on the stored sport.</summary>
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
            logger.Error(LogCategory, $"Picking {sport} for the templates failed.", exception);
            HasSaveFailed = true;
            if (_pickedSport == sport)
            {
                _pickedSport = _savedSport;
                ShowSelection(_savedSport);
            }
        }
    }

    private void ShowSelection(CombatSport sport)
    {
        foreach (var offered in SportOptions)
        {
            offered.IsSelected = offered.Sport == sport;
        }
    }

    [RelayCommand]
    private async Task OpenTemplateAsync(TemplateEntry? entry)
    {
        if (entry is null)
        {
            return;
        }

        logger.Info(LogCategory, $"UserAction: OpenTemplate {entry.TemplateId}");
        HasFailed = false;
        try
        {
            await _saving;
            var plan = await catalog.Handle(new PlanTemplateWorkoutQuery(entry.TemplateId), CancellationToken.None);
            await sheet.ShowAsync(entry.Name, texts.SportSummary(plan), plan);
        }
        catch (Exception exception)
        {
            logger.Error(LogCategory, $"Planning template {entry.TemplateId} failed.", exception);
            HasFailed = true;
        }
    }
}
