using Ccw.Sports.BoxingTrainer.Domain.Workouts;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.CuratedCatalog;

/// <summary>The curated workouts to list and whether some belong to sports the user does not train.</summary>
/// <param name="Workouts">The workouts to show, in catalog order.</param>
/// <param name="HasOtherSports">True when the catalog holds workouts of other sports, shown or not.</param>
public sealed record CuratedBrowse(IReadOnlyList<CuratedWorkout> Workouts, bool HasOtherSports);
