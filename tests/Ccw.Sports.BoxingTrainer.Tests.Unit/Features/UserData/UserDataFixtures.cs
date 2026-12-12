using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Workouts;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.UserData;

/// <summary>Builders for valid user-data objects shared by the UserData tests.</summary>
internal static class UserDataFixtures
{
    public static readonly DateTimeOffset Noon = new(2026, 11, 11, 12, 0, 0, TimeSpan.Zero);

    public static UserPreferences Preferences() =>
        new([CombatSport.MuayThai], TrainingMode.Shadowboxing, ["gloves", "bag"], ["knee-strike", "elbow-strike"]);

    public static WorkoutHistoryEntry History(string id = "h1", DateTimeOffset? completedAt = null, WorkoutCompletionStatus status = WorkoutCompletionStatus.Completed) =>
        new(id, completedAt ?? Noon, CombatSport.Boxing, WorkoutObjective.SpeedAndPower, TimeSpan.FromMinutes(21), status,
            [new PaceAdjustment(TimeSpan.FromSeconds(95), 80), new PaceAdjustment(TimeSpan.FromMinutes(10), 110)], "w1");

    public static FavoriteWorkout Favorite(string id = "f1", DateTimeOffset? savedAt = null, string? name = "Tuesday power") =>
        new(id, savedAt ?? Noon, WorkoutPlanFixtures.Workout(), name);
}
