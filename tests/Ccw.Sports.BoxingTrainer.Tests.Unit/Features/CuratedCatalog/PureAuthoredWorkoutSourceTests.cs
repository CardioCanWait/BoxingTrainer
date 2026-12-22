using System.Text;
using System.Text.Json;
using Ccw.Sports.BoxingTrainer.Domain.Generation;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.CuratedCatalog;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Workouts;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.CuratedCatalog;

[TestFixture]
public sealed class PureAuthoredWorkoutSourceTests
{
    private static string Source(string sport = "boxing", string objective = "technique", string calls = """{"moves":["jab","cross"],"repeat":2}""",
        string ruleset = "standard") => $$"""
        {
          "id": "w1", "version": 3, "sport": "{{sport}}", "ruleset": "{{ruleset}}", "objective": "{{objective}}",
          "skillLevel": "beginner", "trainingMode": "heavyBag", "intensity": 5,
          "warmUp": { "moves": ["arm-circles", "hip-circles"], "restSeconds": 20 },
          "rounds": [ { "durationSeconds": 180, "restSeconds": 45, "difficulty": 4,
                        "calls": [ {{calls}}, {"exercise":"sprawl","seconds":30} ], "finisher": ["jab","cross"] } ],
          "coolDown": { "moves": ["deep-breathing"] }
        }
        """;

    private static readonly DateTimeOffset Now = new(2026, 12, 22, 10, 0, 0, TimeSpan.Zero);

    [Test]
    public void Build_RecordsWhenTheWorkoutWasGenerated() =>
        Assert.That(PureAuthoredWorkoutSource.Build(Source(), Now).Plan.GeneratedAtUtc, Is.EqualTo(Now));

    [Test]
    public void Publish_KeepsTheTimeOfAnUnchangedWorkoutAndRenewsItWhenTheContentChanges()
    {
        var first = PureAuthoredWorkoutSource.Publish(Source(), published: null, Now);

        Assert.Multiple(() =>
        {
            Assert.That(PureAuthoredWorkoutSource.Publish(Source(), first, Now.AddDays(1)), Is.EqualTo(first));
            Assert.That(PureWorkoutPlanJson.Deserialize(PureAuthoredWorkoutSource.Publish(Source(sport: "kickboxing", ruleset: "k-1"), first, Now.AddDays(1))).GeneratedAtUtc,
                Is.EqualTo(Now.AddDays(1)));
        });
    }

    [TestCase("highIntensityConditioning")]
    [TestCase("speedAndExplosiveness")]
    public void Publish_WritesTheFocusNamesAlreadyReleasedAppsRead(string objective)
    {
        using var file = JsonDocument.Parse(PureAuthoredWorkoutSource.Publish(Source(objective: objective), published: null, Now));
        var workout = file.RootElement.GetProperty("workout");
        var round = workout.GetProperty("rounds")[0];

        Assert.Multiple(() =>
        {
            Assert.That(workout.GetProperty("objective").GetString(), Is.EqualTo(objective));
            Assert.That(round.GetProperty("focus").GetString(), Is.EqualTo(objective));
            Assert.That(round.GetProperty("drills")[0].GetProperty("focus").GetString(), Is.EqualTo(objective));
        });
    }

    [Test]
    public void Build_WritesThePlanAsAuthored()
    {
        var authored = PureAuthoredWorkoutSource.Build(Source(), Now);
        var round = authored.Plan.Rounds.Single();

        Assert.Multiple(() =>
        {
            Assert.That(authored.Version, Is.EqualTo(3));
            Assert.That(authored.Plan.IsAuthored, Is.True);
            Assert.That(authored.Plan.WarmUp!.Duration, Is.EqualTo(TimeSpan.FromSeconds(60)));
            Assert.That(authored.Plan.WarmUp.RestAfter, Is.EqualTo(TimeSpan.FromSeconds(20)));
            Assert.That(authored.Plan.CoolDown!.Drills.Single().Techniques.Single().TechniqueId, Is.EqualTo("deep-breathing"));
            Assert.That(round.Duration, Is.EqualTo(TimeSpan.FromSeconds(180)));
            Assert.That(round.RestAfter, Is.EqualTo(TimeSpan.FromSeconds(45)));
            Assert.That(round.Drills.Select(d => d.Id), Is.EqualTo(new[] { "r1-d1", "r1-d2", "r1-d3", "r1-finisher" }));
            Assert.That(round.Drills[1].PerformTime, Is.LessThan(round.Drills[0].PerformTime!.Value), "a repeat needs less recall");
            Assert.That(round.Drills[2].ExecutionMode, Is.EqualTo(DrillExecutionMode.Conditioning));
            Assert.That(round.Drills[3].Duration, Is.EqualTo(TimeSpan.FromSeconds(30)));
            Assert.That(round.Drills[3].IsFinisher, Is.True);
        });
    }

    [Test]
    public void Build_LeavesFiveSecondsAtNormalPaceAfterAPowerCall()
    {
        var power = PureAuthoredWorkoutSource.Build(Source(objective: "speedAndPower"), Now).Plan.Rounds[0].Drills[0];

        Assert.That(CallTiming.AtNominalPace(power.PerformTime!.Value), Is.EqualTo(TimeSpan.FromSeconds(5)));
    }

    [Test]
    public void Build_OutputPassesTheCatalogValidator()
    {
        var authored = PureAuthoredWorkoutSource.Build(Source(), Now);
        var bytes = Encoding.UTF8.GetBytes(PureWorkoutPlanJson.Serialize(authored.Plan));

        var result = PureCuratedWorkoutValidator.Validate(CuratedCatalogFixtures.EntryFor(bytes), bytes);

        Assert.That(result.IsValid, Is.True, result.Message);
    }

    [TestCase("boxing", "standard", """{"moves":["jab","rear-low-kick"]}""")]
    [TestCase("kickboxing", "k-1", """{"moves":["jab","lead-elbow"]}""")]
    [TestCase("boxing", "standard", """{"moves":["jab","flying-headbutt"]}""")]
    [TestCase("boxing", "no-such-ruleset", """{"moves":["jab"]}""")]
    [TestCase("boxing", "standard", """{"repeat":2}""")]
    [TestCase("boxing", "standard", """{"moves":["jab"],"repeat":0}""")]
    public void Build_RefusesWhatCannotBePlayed(string sport, string ruleset, string calls) =>
        Assert.That(() => PureAuthoredWorkoutSource.Build(Source(sport, calls: calls, ruleset: ruleset), Now), Throws.TypeOf<DomainValidationException>());

    [Test]
    public void Build_RefusesAMisspelledProperty() =>
        Assert.That(() => PureAuthoredWorkoutSource.Build(Source(calls: """{"moves":["jab"],"repeats":2}"""), Now), Throws.TypeOf<JsonException>());
}
