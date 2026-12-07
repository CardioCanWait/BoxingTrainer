using Ccw.Sports.BoxingTrainer.Domain.Workouts;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Home;

/// <summary>Catalog identity and sport for one eligible daily Home proposal.</summary>
/// <param name="Id">Stable identity within the proposal set.</param>
/// <param name="Sport">The sport this proposal is planned for.</param>
/// <param name="Objective">The workout objective, used to avoid same-sport duplicate cards.</param>
/// <param name="Source">The catalog that owns the workout.</param>
/// <param name="TemplateId">The built-in template id, or null for a curated workout.</param>
public sealed record HomeWorkoutProposalCandidate(
    string Id,
    CombatSport Sport,
    WorkoutObjective Objective,
    HomeWorkoutProposalSource Source,
    string? TemplateId);
