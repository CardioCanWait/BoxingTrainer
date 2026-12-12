using Ccw.Sports.BoxingTrainer.Domain.Workouts;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Catalog;

/// <summary>The sports available to browse, the user's training sports, and the sport selected for workout discovery.</summary>
/// <param name="Sports">All catalog sports in sport order.</param>
/// <param name="Selected">The picked sport, one of <paramref name="Sports"/>.</param>
/// <param name="TrainingSports">The sports the user has enabled in Training Settings.</param>
public sealed record TemplateSports(IReadOnlyList<CombatSport> Sports, CombatSport Selected, IReadOnlyList<CombatSport> TrainingSports);
