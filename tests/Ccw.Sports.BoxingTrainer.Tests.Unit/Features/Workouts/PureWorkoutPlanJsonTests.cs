using System.Text.Json;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Workouts;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Workouts;

[TestFixture]
public sealed class PureWorkoutPlanJsonTests
{
    private const string GoldenV1 = """
        {
          "schemaVersion": 1,
          "workout": {
            "id": "w-golden",
            "sport": "muayThai",
            "rulesetId": "muay-thai-standard",
            "objective": "technique",
            "skillLevel": "intermediate",
            "trainingMode": "heavyBag",
            "intensity": 7,
            "templateId": "muay-thai-fight-rounds",
            "generatorVersion": "1.0.0",
            "ruleSetVersion": "2026.1",
            "randomSeed": 42,
            "rounds": [
              {
                "id": "r1",
                "focus": "speedAndPower",
                "durationMs": 180000,
                "relativeDifficulty": 6,
                "restAfterMs": 60000,
                "intervals": {
                  "workMs": 30000,
                  "restMs": 15000,
                  "repetitions": 3
                },
                "drills": [
                  {
                    "id": "d1",
                    "focus": "speedAndPower",
                    "executionMode": "coachPacedRepetition",
                    "durationMs": 90000,
                    "commandIntervalMs": 1500,
                    "repeatIntervalMs": 6000,
                    "isFinisher": true,
                    "techniques": [
                      {
                        "id": "jab",
                        "category": "punch",
                        "limb": "leadHand",
                        "targetLevel": "none"
                      },
                      {
                        "id": "rear-low-kick",
                        "category": "kick",
                        "limb": "rearLeg",
                        "targetLevel": "low"
                      }
                    ]
                  }
                ]
              }
            ]
          }
        }
        """;

    private static WorkoutPlan GoldenPlan(
        WorkoutObjective goal = WorkoutObjective.Technique,
        WorkoutObjective roundFocus = WorkoutObjective.SpeedAndPower,
        WorkoutObjective drillFocus = WorkoutObjective.SpeedAndPower) => new(
        "w-golden", CombatSport.MuayThai, "muay-thai-standard", goal, SkillLevel.Intermediate, TrainingMode.HeavyBag, 7,
        [
            new RoundPlan(
                "r1", roundFocus, TimeSpan.FromSeconds(180),
                [
                    new DrillPlan(
                        "d1", drillFocus, DrillExecutionMode.CoachPacedRepetition,
                        [WorkoutPlanFixtures.Jab(), WorkoutPlanFixtures.RearLowKick()],
                        TimeSpan.FromSeconds(90), TimeSpan.FromMilliseconds(1500), TimeSpan.FromSeconds(6), isFinisher: true),
                ],
                6, TimeSpan.FromSeconds(60), new IntervalSchedule(TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(15), 3)),
        ],
        templateId: "muay-thai-fight-rounds", generatorVersion: "1.0.0", ruleSetVersion: "2026.1", randomSeed: 42);

    private static string Normalize(string text) => text.ReplaceLineEndings("\n");

    [Test]
    public void Serialize_ProducesTheGoldenSchemaV1Document() =>
        Assert.That(Normalize(PureWorkoutPlanJson.Serialize(GoldenPlan())), Is.EqualTo(Normalize(GoldenV1)));

    [TestCase(WorkoutObjective.Technique, "technique")]
    [TestCase(WorkoutObjective.SpeedAndPower, "speedAndPower")]
    [TestCase(WorkoutObjective.AerobicConditioning, "aerobicConditioning")]
    [TestCase(WorkoutObjective.HighIntensityIntervalTraining, "highIntensityIntervalTraining")]
    public void Serialize_UsesOnlyCanonicalObjectiveWireNames(WorkoutObjective objective, string wireName)
    {
        var json = PureWorkoutPlanJson.Serialize(GoldenPlan(objective));

        Assert.That(json, Does.Contain($"\"objective\": \"{wireName}\""));
    }

    [Test]
    public void Deserialize_GoldenSchemaV1Document_ReconstructsThePlan() =>
        Assert.That(PureWorkoutPlanJson.Deserialize(GoldenV1), Is.EqualTo(GoldenPlan()));

    [TestCase("coordination", WorkoutObjective.Technique)]
    [TestCase("fightOriented", WorkoutObjective.Technique)]
    [TestCase("speedAndExplosiveness", WorkoutObjective.SpeedAndPower)]
    [TestCase("power", WorkoutObjective.SpeedAndPower)]
    [TestCase("mixedConditioning", WorkoutObjective.AerobicConditioning)]
    [TestCase("highIntensityConditioning", WorkoutObjective.HighIntensityIntervalTraining)]
    public void Deserialize_LegacyObjectiveNames_MigrateToTheFourCurrentFocuses(string oldName, WorkoutObjective expectedGoal)
    {
        var legacy = GoldenV1.Replace("\"objective\": \"technique\"", $"\"objective\": \"{oldName}\"");

        Assert.That(PureWorkoutPlanJson.Deserialize(legacy), Is.EqualTo(GoldenPlan(expectedGoal)));
    }

    [TestCase("speedAndExplosiveness", WorkoutObjective.SpeedAndPower)]
    [TestCase("power", WorkoutObjective.SpeedAndPower)]
    [TestCase("coordination", WorkoutObjective.Technique)]
    [TestCase("fightOriented", WorkoutObjective.Technique)]
    [TestCase("mixedConditioning", WorkoutObjective.AerobicConditioning)]
    [TestCase("highIntensityConditioning", WorkoutObjective.HighIntensityIntervalTraining)]
    public void Deserialize_LegacyRoundAndDrillFocusNames_MigrateToCurrentFocuses(string oldName, WorkoutObjective expectedFocus)
    {
        var legacy = GoldenV1.Replace("\"focus\": \"speedAndPower\"", $"\"focus\": \"{oldName}\"");

        Assert.That(PureWorkoutPlanJson.Deserialize(legacy), Is.EqualTo(GoldenPlan(roundFocus: expectedFocus, drillFocus: expectedFocus)));
    }

    [Test]
    public void RoundTrip_FullPlanWithWarmUpCoolDownAndEveryOptionalField_IsLossless()
    {
        var warmUp = new RoundPlan("wu", WorkoutObjective.Technique, TimeSpan.FromSeconds(120), [WorkoutPlanFixtures.Drill("wu-d", DrillExecutionMode.TimedSelfPacedRepetition, 100)], 1, TimeSpan.FromSeconds(30));
        var coolDown = new RoundPlan("cd", WorkoutObjective.AerobicConditioning, TimeSpan.FromSeconds(90), [WorkoutPlanFixtures.Drill("cd-d", DrillExecutionMode.ContinuousSequence, 90)], 1, TimeSpan.Zero);
        var main = new RoundPlan("r1", WorkoutObjective.HighIntensityIntervalTraining, TimeSpan.FromSeconds(240),
            [WorkoutPlanFixtures.Drill("a", DrillExecutionMode.CoachPacedRepetition, 60), WorkoutPlanFixtures.Drill("b", DrillExecutionMode.Conditioning, 60)],
            9, TimeSpan.FromMilliseconds(45_500), new IntervalSchedule(TimeSpan.FromMilliseconds(20_250), TimeSpan.FromSeconds(10), 5));
        var plan = new WorkoutPlan("w1", CombatSport.Kickboxing, "k-1", WorkoutObjective.AerobicConditioning, SkillLevel.Advanced, TrainingMode.HeavyBag, 10,
            [main], warmUp, coolDown, "tpl", "gen-1", "rules-3", -7, DateTimeOffset.Parse("2026-12-18T20:13:13Z"));

        var json = PureWorkoutPlanJson.Serialize(plan);
        var restored = PureWorkoutPlanJson.Deserialize(json);
        using var document = JsonDocument.Parse(json);
        var generatedAtUtc = document.RootElement.GetProperty("workout").GetProperty("generatedAtUtc").GetDateTimeOffset();

        Assert.Multiple(() =>
        {
            Assert.That(restored, Is.EqualTo(plan));
            Assert.That(generatedAtUtc.Offset, Is.EqualTo(TimeSpan.Zero));
            Assert.That(restored.TotalDuration, Is.EqualTo(plan.TotalDuration));
            Assert.That(PureWorkoutPlanJson.Serialize(restored), Is.EqualTo(PureWorkoutPlanJson.Serialize(plan)));
        });
    }

    [Test]
    public void PlanJson_RoundTripsCalledCombination()
    {
        var called = new DrillPlan("c", WorkoutObjective.Technique, DrillExecutionMode.CalledCombination, [WorkoutPlanFixtures.Jab()],
            TimeSpan.FromSeconds(6), TimeSpan.FromMilliseconds(450), performTime: TimeSpan.FromMilliseconds(4200));
        var plan = new WorkoutPlan("w-called", CombatSport.Boxing, "standard", WorkoutObjective.Technique, SkillLevel.Beginner, TrainingMode.HeavyBag, 5,
            [new RoundPlan("r1", WorkoutObjective.Technique, TimeSpan.FromSeconds(120), [called], 5, TimeSpan.Zero)]);

        var json = PureWorkoutPlanJson.Serialize(plan);

        Assert.Multiple(() =>
        {
            Assert.That(json, Does.Contain("\"calledCombination\"").And.Contain("\"performTimeMs\": 4200"));
            Assert.That(PureWorkoutPlanJson.Deserialize(json), Is.EqualTo(plan));
        });
    }

    [Test]
    public void RoundTrip_MinimalPlan_OmitsOptionalValuesAndRestoresNulls()
    {
        var plan = WorkoutPlanFixtures.Workout();

        var json = PureWorkoutPlanJson.Serialize(plan);
        var restored = PureWorkoutPlanJson.Deserialize(json);

        Assert.Multiple(() =>
        {
            Assert.That(json, Does.Not.Contain("warmUp").And.Not.Contain("performTimeMs").And.Not.Contain("templateId").And.Not.Contain("randomSeed").And.Not.Contain("intervals"));
            Assert.That(restored, Is.EqualTo(plan));
            Assert.That(restored.WarmUp, Is.Null);
            Assert.That(restored.RandomSeed, Is.Null);
        });
    }

    [Test]
    public void RoundTrip_CoversEverySportObjectiveModeCategoryLimbAndTargetLevel()
    {
        foreach (var sport in Enum.GetValues<CombatSport>())
        foreach (var objective in Enum.GetValues<WorkoutObjective>())
        {
            var techniques = (from category in Enum.GetValues<TechniqueCategory>()
                              from limb in Enum.GetValues<StanceLimb>()
                              from level in Enum.GetValues<TargetLevel>()
                              select new TechniqueCall($"{category}-{limb}-{level}", category, limb, level)).ToList();
            var drills = Enum.GetValues<DrillExecutionMode>()
                .Select(mode => new DrillPlan($"d-{mode}", objective, mode, techniques, TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(1),
                    mode == DrillExecutionMode.CoachPacedRepetition ? TimeSpan.FromSeconds(3) : null,
                    performTime: mode == DrillExecutionMode.CalledCombination ? TimeSpan.FromSeconds(4) : null)).ToList();
            var round = new RoundPlan("r", objective, TimeSpan.FromSeconds(60), drills, 5, TimeSpan.Zero);
            foreach (var level in Enum.GetValues<SkillLevel>())
            foreach (var mode in Enum.GetValues<TrainingMode>())
            {
                var plan = new WorkoutPlan("w", sport, "rs", objective, level, mode, 5, [round]);

                Assert.That(PureWorkoutPlanJson.Deserialize(PureWorkoutPlanJson.Serialize(plan)), Is.EqualTo(plan), $"{sport}/{objective}/{level}/{mode}");
            }
        }
    }

    [Test]
    public void Deserialize_IgnoresUnknownProperties_ForAdditiveCompatibility()
    {
        var json = GoldenV1.Replace("\"intensity\": 7,", "\"intensity\": 7, \"futureField\": {\"x\": 1},");

        Assert.That(PureWorkoutPlanJson.Deserialize(json), Is.EqualTo(GoldenPlan()));
    }

    [Test]
    public void Deserialize_MissingSchemaVersion_Fails() =>
        AssertFails("""{ "workout": {} }""", WorkoutPlanJsonError.MissingSchemaVersion);

    [TestCase(0)]
    [TestCase(2)]
    [TestCase(99)]
    public void Deserialize_UnsupportedSchemaVersion_Fails(int version) =>
        AssertFails($$"""{ "schemaVersion": {{version}} }""", WorkoutPlanJsonError.UnsupportedSchemaVersion);

    [TestCase("")]
    [TestCase("not json")]
    [TestCase("{ \"schemaVersion\": \"one\" }")]
    [TestCase("[]")]
    [TestCase("null")]
    [TestCase("{ \"schemaVersion\": 1.5 }")]
    [TestCase("{ \"schemaVersion\": 1 } trailing")]
    [TestCase("{ \"schemaVersion\": 1, ")]
    public void Deserialize_Malformed_Fails(string json) =>
        AssertFails(json, WorkoutPlanJsonError.Malformed);

    [Test]
    public void Deserialize_NullOrRepeatedSchemaVersion_FollowsTheLastOccurrence()
    {
        AssertFails("""{ "schemaVersion": 1, "schemaVersion": null }""", WorkoutPlanJsonError.MissingSchemaVersion);
        AssertFails("""{ "schemaVersion": 1, "schemaVersion": 2 }""", WorkoutPlanJsonError.UnsupportedSchemaVersion);
        Assert.That(PureWorkoutPlanJson.Deserialize(GoldenV1.Replace("\"schemaVersion\": 1,", "\"schemaVersion\": 7, \"schemaVersion\": 1,")), Is.EqualTo(GoldenPlan()));
    }

    [Test]
    public void Deserialize_SchemaVersionAfterNestedContent_IsStillFound() =>
        AssertFails("""{ "workout": { "schemaVersion": 1, "x": [1, {"schemaVersion": 1}] }, "schemaVersion": 5 }""", WorkoutPlanJsonError.UnsupportedSchemaVersion);

    [Test]
    public void Deserialize_UnknownEnumValue_FailsAsInvalidContent() =>
        AssertFails(GoldenV1.Replace("\"muayThai\"", "\"lethwei\""), WorkoutPlanJsonError.InvalidContent);

    [Test]
    public void Deserialize_MissingRequiredField_FailsAsInvalidContent()
    {
        AssertFails(GoldenV1.Replace("\"rulesetId\": \"muay-thai-standard\",", string.Empty), WorkoutPlanJsonError.InvalidContent);
        AssertFails("""{ "schemaVersion": 1 }""", WorkoutPlanJsonError.InvalidContent);
    }

    [Test]
    public void Deserialize_ViolatedInvariant_FailsAsInvalidContent()
    {
        AssertFails(GoldenV1.Replace("\"intensity\": 7", "\"intensity\": 70"), WorkoutPlanJsonError.InvalidContent);
        AssertFails(GoldenV1.Replace("\"durationMs\": 180000", "\"durationMs\": 10"), WorkoutPlanJsonError.InvalidContent);
        AssertFails(GoldenV1.Replace("\"durationMs\": 180000", "\"durationMs\": 99999999999"), WorkoutPlanJsonError.InvalidContent);
        AssertFails(GoldenV1.Replace("\"repeatIntervalMs\": 6000,", string.Empty), WorkoutPlanJsonError.InvalidContent);
    }

    [Test]
    public void Deserialize_NullCollectionItems_FailAsInvalidContent()
    {
        AssertFails(GoldenV1.Replace("\"rounds\": [", "\"rounds\": [null,"), WorkoutPlanJsonError.InvalidContent);
        AssertFails(GoldenV1.Replace("\"drills\": [", "\"drills\": [null,"), WorkoutPlanJsonError.InvalidContent);
        AssertFails(GoldenV1.Replace("\"techniques\": [", "\"techniques\": [null,"), WorkoutPlanJsonError.InvalidContent);
    }

    [Test]
    public void Serialize_Null_Throws() =>
        Assert.Throws<ArgumentNullException>(() => PureWorkoutPlanJson.Serialize(null!));

    private static void AssertFails(string json, WorkoutPlanJsonError expected)
    {
        var ex = Assert.Throws<WorkoutPlanJsonException>(() => PureWorkoutPlanJson.Deserialize(json));
        Assert.That(ex!.Error, Is.EqualTo(expected), ex.Message);
    }
}
