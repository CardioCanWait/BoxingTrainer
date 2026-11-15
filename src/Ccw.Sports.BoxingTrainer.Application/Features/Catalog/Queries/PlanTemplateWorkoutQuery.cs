namespace Ccw.Sports.BoxingTrainer.Application.Features.Catalog.Queries;

/// <summary>Asks for a playable plan of one catalog template on the user's sport and equipment mode.</summary>
/// <param name="TemplateId">Id of a template from the catalog.</param>
public sealed record PlanTemplateWorkoutQuery(string TemplateId);
