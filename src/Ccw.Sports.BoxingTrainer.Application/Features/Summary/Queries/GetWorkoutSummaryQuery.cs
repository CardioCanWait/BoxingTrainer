using Ccw.Sports.BoxingTrainer.Domain.Workouts;

namespace Ccw.Sports.BoxingTrainer.Application.Features.Summary.Queries;

/// <summary>Asks for the read-only outline of a workout (goal, blocks, drills, rests) so it can be shown as a text summary before the workout is started.</summary>
/// <param name="Plan">The workout to describe.</param>
public sealed record GetWorkoutSummaryQuery(WorkoutPlan Plan);
