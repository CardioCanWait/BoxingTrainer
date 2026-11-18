using Ccw.Sports.BoxingTrainer.Domain.Workouts;

namespace Ccw.Sports.BoxingTrainer.Application.Features.Customization.Queries;

/// <summary>Asks for the customization choices that describe an existing workout, so the customization screen can open prefilled from the workout the user tapped.</summary>
/// <param name="Plan">The workout whose shape (objective, equipment, rounds, round length, rest, technique families) is read.</param>
public sealed record GetCustomWorkoutForPlanQuery(WorkoutPlan Plan);
