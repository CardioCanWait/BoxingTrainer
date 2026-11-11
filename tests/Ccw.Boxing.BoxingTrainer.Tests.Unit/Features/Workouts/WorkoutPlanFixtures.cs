using Ccw.Boxing.BoxingTrainer.Domain.Workouts;

namespace Ccw.Boxing.BoxingTrainer.Tests.Unit.Features.Workouts;

/// <summary>Builders for valid workout-plan objects shared by the Workouts tests.</summary>
internal static class WorkoutPlanFixtures
{
    public static TechniqueCall Jab() => new("jab", TechniqueCategory.Punch, StanceLimb.LeadHand);

    public static TechniqueCall Cross() => new("cross", TechniqueCategory.Punch, StanceLimb.RearHand);

    public static TechniqueCall RearLowKick() => new("rear-low-kick", TechniqueCategory.Kick, StanceLimb.RearLeg, TargetLevel.Low);

    public static DrillPlan Drill(string id = "d1", DrillExecutionMode mode = DrillExecutionMode.IndividualCommands, int seconds = 60) =>
        new(id, WorkoutObjective.Technique, mode, [Jab(), Cross()], TimeSpan.FromSeconds(seconds), TimeSpan.FromSeconds(2),
            mode == DrillExecutionMode.CoachPacedRepetition ? TimeSpan.FromSeconds(6) : null);

    public static RoundPlan Round(string id = "r1", int roundSeconds = 180, int restSeconds = 60, params DrillPlan[] drills) =>
        new(id, WorkoutObjective.Technique, TimeSpan.FromSeconds(roundSeconds), drills.Length == 0 ? [Drill($"{id}-d")] : drills, 3,
            TimeSpan.FromSeconds(restSeconds));

    public static WorkoutPlan Workout(RoundPlan[]? rounds = null, RoundPlan? warmUp = null, RoundPlan? coolDown = null) =>
        new("w1", CombatSport.Boxing, "boxing-standard", WorkoutObjective.Technique, SkillLevel.Beginner, TrainingMode.Shadowboxing, 4,
            rounds ?? [Round("r1"), Round("r2")], warmUp, coolDown);
}
