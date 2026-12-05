using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Recommendations;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Workouts;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Recommendations;

/// <summary>Builders for recommendation test data: history entries at fixed day offsets, curated workouts and inputs.</summary>
internal static class RecommendationFixtures
{
    private static readonly DateTimeOffset Origin = new(2026, 10, 1, 18, 0, 0, TimeSpan.Zero);

    public static WorkoutHistoryEntry Entry(
        string id,
        int day,
        WorkoutObjective objective,
        WorkoutCompletionStatus status = WorkoutCompletionStatus.Completed,
        string? planId = null) =>
        new(id, Origin.AddDays(day), CombatSport.Boxing, objective, TimeSpan.FromMinutes(20), status, workoutPlanId: planId);

    public static CuratedWorkout Curated(
        string id,
        WorkoutObjective objective,
        CombatSport sport = CombatSport.Boxing,
        SkillLevel skill = SkillLevel.Beginner,
        TrainingMode mode = TrainingMode.HeavyBag) =>
        new(new WorkoutPlan(id, sport, "standard", objective, skill, mode, 4, [WorkoutPlanFixtures.Round("r1")]), 1);

    public static RecommendationInput Input(
        IEnumerable<WorkoutHistoryEntry>? history = null,
        IEnumerable<CuratedWorkout>? curated = null,
        UserPreferences? preferences = null) =>
        new(preferences ?? UserPreferences.Default, [.. history ?? []], [.. curated ?? []]);
}
