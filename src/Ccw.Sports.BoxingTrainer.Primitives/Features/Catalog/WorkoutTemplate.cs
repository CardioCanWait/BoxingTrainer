using Ccw.Sports.BoxingTrainer.Domain.Workouts;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Catalog;

/// <summary>A stable localized key connecting one supported workout focus to its generated-workout action.</summary>
/// <param name="Id">Stable key used for the focus-specific action's localized text.</param>
/// <param name="Objective">The focus used when a new workout is generated.</param>
public sealed record WorkoutTemplate(string Id, WorkoutObjective Objective);
