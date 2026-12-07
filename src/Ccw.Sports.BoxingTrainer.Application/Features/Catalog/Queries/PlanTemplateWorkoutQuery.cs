using Ccw.Sports.BoxingTrainer.Domain.Workouts;

namespace Ccw.Sports.BoxingTrainer.Application.Features.Catalog.Queries;

/// <summary>Asks for a playable plan of one catalog template on the user's selected sport and equipment mode.</summary>
/// <param name="TemplateId">Id of a template from the catalog.</param>
/// <param name="Sport">Optional selected sport for a caller such as Home; omitted to use the sport chosen on Templates.</param>
/// <param name="Seed">Optional deterministic seed for a daily proposal; omitted to use the existing UTC-day seed.</param>
public sealed record PlanTemplateWorkoutQuery(string TemplateId, CombatSport? Sport = null, int? Seed = null);
