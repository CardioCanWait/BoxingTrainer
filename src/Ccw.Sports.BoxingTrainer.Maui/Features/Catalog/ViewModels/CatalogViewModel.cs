using Ccw.Sports.BoxingTrainer.Application.Features.Catalog.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Catalog.Services;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;
using Ccw.Foundation.Logging.Abstractions;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Ccw.Sports.BoxingTrainer.Maui.Features.Catalog.ViewModels;

/// <summary>
/// View model of the template catalog: lists the ready-made workouts grouped by training objective and opens the shared Start Workout pop-up for the chosen one, planning it
/// on the sport and equipment mode from the user's preferences through <see cref="WorkoutCatalogService"/>.
/// </summary>
public partial class CatalogViewModel(WorkoutCatalogService catalog, WorkoutTexts texts, StartWorkoutSheetService sheet, IAppLogger logger) : ObservableObject
{
    private const string LogCategory = "Catalog";

    [ObservableProperty]
    private IReadOnlyList<TemplateSection> sections = [];

    [ObservableProperty]
    private bool hasFailed;

    [RelayCommand]
    private void Load() => Sections = texts.CreateTemplateSections(catalog.Handle(new GetTemplateCatalogQuery()));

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
