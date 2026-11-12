using Ccw.Boxing.BoxingTrainer.Domain.Adaptation;
using Ccw.Boxing.BoxingTrainer.Domain.UserData;
using Ccw.Boxing.BoxingTrainer.Domain.Workouts;
using Ccw.Boxing.BoxingTrainer.Primitives.Features.Recommendations;
using Ccw.Boxing.BoxingTrainer.Tests.Unit.Features.Workouts;

namespace Ccw.Boxing.BoxingTrainer.Tests.Unit.Features.Recommendations;

/// <summary>Builders for recommendation test data: history entries at fixed day offsets, profiles per skill level, curated workouts and inputs.</summary>
internal static class RecommendationFixtures
{
    private static readonly DateTimeOffset Origin = new(2026, 10, 1, 18, 0, 0, TimeSpan.Zero);

    public static readonly AdaptationProfile Beginner = new(4, 100, 2);

    public static readonly AdaptationProfile Intermediate = new(5, 100, 5);

    public static readonly AdaptationProfile Advanced = new(7, 100, 8);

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
        AdaptationProfile? profile = null,
        IEnumerable<WorkoutHistoryEntry>? history = null,
        IEnumerable<CuratedWorkout>? curated = null,
        UserPreferences? preferences = null) =>
        new(preferences ?? UserPreferences.Default, profile ?? Beginner, [.. history ?? []], [.. curated ?? []]);
}
