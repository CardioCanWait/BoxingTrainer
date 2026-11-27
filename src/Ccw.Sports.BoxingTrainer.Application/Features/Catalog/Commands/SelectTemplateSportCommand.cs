using Ccw.Sports.BoxingTrainer.Domain.Workouts;

namespace Ccw.Sports.BoxingTrainer.Application.Features.Catalog.Commands;

/// <summary>Picks the sport templates are planned for. Handled by <c>WorkoutCatalogService</c>.</summary>
public sealed record SelectTemplateSportCommand(CombatSport Sport);
