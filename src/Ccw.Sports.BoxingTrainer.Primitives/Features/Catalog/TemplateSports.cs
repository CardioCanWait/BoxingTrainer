using Ccw.Sports.BoxingTrainer.Domain.Workouts;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Catalog;

/// <summary>The sports the template screen can switch between and the one templates are planned for.</summary>
/// <param name="Sports">The sports the user trains, in sport order.</param>
/// <param name="Selected">The picked sport, one of <paramref name="Sports"/>.</param>
public sealed record TemplateSports(IReadOnlyList<CombatSport> Sports, CombatSport Selected);
