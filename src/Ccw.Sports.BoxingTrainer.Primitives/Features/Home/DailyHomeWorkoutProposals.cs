using Ccw.Sports.BoxingTrainer.Domain.Workouts;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Home;

/// <summary>The selected daily Home set: the first plan is featured and the remaining plans appear as compact proposal cards.</summary>
/// <param name="Plans">The featured plan followed by up to four compact-card plans.</param>
/// <param name="LocalDate">The local calendar date used to select the proposal set.</param>
public sealed record DailyHomeWorkoutProposals(IReadOnlyList<WorkoutPlan> Plans, DateOnly LocalDate);
