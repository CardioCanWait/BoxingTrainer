using Ccw.Sports.BoxingTrainer.Domain.Workouts;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Catalog;

/// <summary>A stable key naming one generation recipe: a supported workout focus and the id its planned workouts carry.</summary>
/// <param name="Id">Stable key of the recipe; part of the ids of the plans generated from it.</param>
/// <param name="Objective">The focus used when a new workout is generated.</param>
public sealed record WorkoutTemplate(string Id, WorkoutObjective Objective);
