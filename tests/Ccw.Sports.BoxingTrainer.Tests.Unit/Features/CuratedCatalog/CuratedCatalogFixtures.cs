using System.Security.Cryptography;
using System.Text;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.CuratedCatalog;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Workouts;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Workouts;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.CuratedCatalog;

/// <summary>Builds catalog entries and the matching workout bytes for the curated-catalog tests.</summary>
internal static class CuratedCatalogFixtures
{
    public static byte[] WorkoutBytes(WorkoutPlan? plan = null) =>
        Encoding.UTF8.GetBytes(PureWorkoutPlanJson.Serialize(plan ?? WorkoutPlanFixtures.CalledWorkout()));

    public static CuratedCatalogEntry EntryFor(byte[] bytes, string id = "w1", int version = 1, string path = "workouts/w1.json") =>
        new(id, version, path, Convert.ToHexStringLower(SHA256.HashData(bytes)), bytes.Length);

    public static WorkoutPlan BoxingWorkoutWithKick() =>
        WorkoutPlanFixtures.Workout(rounds:
        [
            WorkoutPlanFixtures.Round("r1", drills: new DrillPlan(
                "d-kick", WorkoutObjective.Technique, DrillExecutionMode.CalledCombination,
                [WorkoutPlanFixtures.RearLowKick()], TimeSpan.FromSeconds(10), TimeSpan.FromMilliseconds(450), performTime: TimeSpan.FromSeconds(3))),
        ]);
}
