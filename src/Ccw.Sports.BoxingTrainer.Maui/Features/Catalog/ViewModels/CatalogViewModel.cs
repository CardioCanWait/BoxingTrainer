using Ccw.Sports.BoxingTrainer.Application.Features.Catalog.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Catalog.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Catalog.Services;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;
using Ccw.Foundation.Logging.Abstractions;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Ccw.Sports.BoxingTrainer.Maui.Features.Catalog.ViewModels;

/// <summary>
/// View model of the template catalog: lists the ready-made workouts grouped by training objective and opens the shared Start Workout pop-up for the chosen one,
/// planned on the equipment mode from the user's preferences through <see cref="WorkoutCatalogService"/>. Someone who trains several sports also gets a switch
/// that picks the sport templates are planned for; the pick is saved.
/// </summary>
public partial class CatalogViewModel(WorkoutCatalogService catalog, WorkoutTexts texts, StartWorkoutSheetService sheet, IAppLogger logger) : ObservableObject
{
    private const string LogCategory = "Catalog";

    private CombatSport _selectedSport;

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
            var sports = await catalog.Handle(new GetTemplateSportsQuery(), CancellationToken.None);
            _selectedSport = sports.Selected;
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

    [RelayCommand]
    private async Task SelectSportAsync(SportOption? option)
    {
        if (option is null || option.Sport == _selectedSport)
        {
            return;
        }

        logger.Info(LogCategory, $"UserAction: SelectTemplateSport {option.Sport}");
        HasSaveFailed = false;
        try
        {
            await catalog.Handle(new SelectTemplateSportCommand(option.Sport), CancellationToken.None);
            _selectedSport = option.Sport;
        }
        catch (Exception exception)
        {
            logger.Error(LogCategory, $"Picking {option.Sport} for the templates failed.", exception);
            HasSaveFailed = true;
        }

        foreach (var offered in SportOptions)
        {
            offered.IsSelected = offered.Sport == _selectedSport;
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
            var plan = await catalog.Handle(new PlanTemplateWorkoutQuery(entry.TemplateId), CancellationToken.None);
            await sheet.ShowAsync(entry.Name, entry.Summary, plan);
        }
        catch (Exception exception)
        {
            logger.Error(LogCategory, $"Planning template {entry.TemplateId} failed.", exception);
            HasFailed = true;
        }
    }
}
