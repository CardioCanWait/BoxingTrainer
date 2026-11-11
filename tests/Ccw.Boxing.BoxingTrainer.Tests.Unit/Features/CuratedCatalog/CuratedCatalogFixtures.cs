using System.Security.Cryptography;
using System.Text;
using Ccw.Boxing.BoxingTrainer.Domain.Workouts;
using Ccw.Boxing.BoxingTrainer.Primitives.Features.CuratedCatalog;
using Ccw.Boxing.BoxingTrainer.Primitives.Features.Workouts;
using Ccw.Boxing.BoxingTrainer.Tests.Unit.Features.Workouts;

namespace Ccw.Boxing.BoxingTrainer.Tests.Unit.Features.CuratedCatalog;

/// <summary>Builds catalog entries and the matching workout bytes for the curated-catalog tests.</summary>
internal static class CuratedCatalogFixtures
{
    public static byte[] WorkoutBytes(WorkoutPlan? plan = null) =>
        Encoding.UTF8.GetBytes(PureWorkoutPlanJson.Serialize(plan ?? WorkoutPlanFixtures.Workout()));

    public static CuratedCatalogEntry EntryFor(byte[] bytes, string id = "w1", int version = 1, string path = "workouts/w1.json") =>
        new(id, version, path, Convert.ToHexStringLower(SHA256.HashData(bytes)), bytes.Length);

    public static WorkoutPlan BoxingWorkoutWithKick() =>
        WorkoutPlanFixtures.Workout(rounds:
        [
            WorkoutPlanFixtures.Round("r1", drills: new DrillPlan(
                "d-kick", WorkoutObjective.Technique, DrillExecutionMode.IndividualCommands,
                [WorkoutPlanFixtures.RearLowKick()], TimeSpan.FromSeconds(60), TimeSpan.FromSeconds(2))),
        ]);
}
