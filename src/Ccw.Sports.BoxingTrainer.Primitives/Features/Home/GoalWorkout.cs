using Ccw.Sports.BoxingTrainer.Domain.Workouts;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Home;

/// <summary>A goal-based workout of the home screen: the training goal and the playable plan for it.</summary>
/// <param name="Objective">The training goal.</param>
/// <param name="Plan">The planned workout.</param>
public sealed record GoalWorkout(WorkoutObjective Objective, WorkoutPlan Plan);
