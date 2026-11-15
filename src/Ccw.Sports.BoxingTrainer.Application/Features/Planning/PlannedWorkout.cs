using Ccw.Sports.BoxingTrainer.Domain.Validation;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;

namespace Ccw.Sports.BoxingTrainer.Application.Features.Planning;

/// <summary>A planned workout together with its deterministic validation report and quality score.</summary>
/// <param name="Plan">The workout.</param>
/// <param name="Report">The validator's findings for the plan.</param>
/// <param name="Score">The quality score derived from the plan and report.</param>
public sealed record PlannedWorkout(WorkoutPlan Plan, WorkoutValidationReport Report, WorkoutQualityScore Score);
