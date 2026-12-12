using Ccw.Sports.BoxingTrainer.Domain.Planning;
using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Planning;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Planning;

[TestFixture]
public sealed class PureWorkoutBatchArgumentsTests
{
    [Test]
    public void OutOnly_UsesDefaultsCoveringEverything()
    {
        var result = PureWorkoutBatchArguments.Parse(["--out", "/tmp/x"]);

        Assert.That(result.Error, Is.Null);
        Assert.That(result.OutputDirectory, Is.EqualTo("/tmp/x"));
        var spec = result.Spec!;
        Assert.That(spec.Rulesets, Is.EquivalentTo(SportRuleset.All));
        Assert.That(spec.Skills, Has.Length.EqualTo(3));
        Assert.That(spec.Strategies, Has.Length.EqualTo(2));
        Assert.That(spec.Objectives, Has.Length.EqualTo(4));
        Assert.That(spec.RoundCounts, Is.EqualTo(new[] { 4 }));
        Assert.That(spec.Seeds, Is.EqualTo(new[] { 1 }));
        Assert.That(spec.RoundDuration, Is.EqualTo(TimeSpan.FromMinutes(3)));
        Assert.That(spec.Intensity, Is.EqualTo(6));
    }

    [Test]
    public void Lists_AreParsedCaseInsensitively()
    {
        var result = PureWorkoutBatchArguments.Parse(["--rulesets", "Boxing/Standard,kickboxing/K-1", "--skills", "BEGINNER,advanced", "--strategies", "technicalProgression",
            "--objectives", "power", "--rounds", "2,5", "--seeds", "7,8,9", "--round-minutes", "2", "--intensity", "8", "--out", "o"]);

        var spec = result.Spec!;
        Assert.That(spec.Rulesets.Select(r => r.ToString()), Is.EqualTo(new[] { "Boxing/standard", "Kickboxing/k-1" }));
        Assert.That(spec.Skills, Is.EqualTo(new[] { SkillLevel.Beginner, SkillLevel.Advanced }));
        Assert.That(spec.Strategies, Is.EqualTo(new[] { ProgressionStrategy.TechnicalProgression }));
        Assert.That(spec.Objectives, Is.EqualTo(new[] { WorkoutObjective.SpeedAndPower }));
        Assert.That(spec.RoundCounts, Is.EqualTo(new[] { 2, 5 }));
        Assert.That(spec.Seeds, Is.EqualTo(new[] { 7, 8, 9 }));
        Assert.That(spec.RoundDuration, Is.EqualTo(TimeSpan.FromMinutes(2)));
        Assert.That(spec.Intensity, Is.EqualTo(8));
    }

    [TestCase("technique", WorkoutObjective.Technique)]
    [TestCase("speedAndPower", WorkoutObjective.SpeedAndPower)]
    [TestCase("aerobicConditioning", WorkoutObjective.AerobicConditioning)]
    [TestCase("highIntensityIntervalTraining", WorkoutObjective.HighIntensityIntervalTraining)]
    [TestCase("coordination", WorkoutObjective.Technique)]
    [TestCase("fightOriented", WorkoutObjective.Technique)]
    [TestCase("speedAndExplosiveness", WorkoutObjective.SpeedAndPower)]
    [TestCase("power", WorkoutObjective.SpeedAndPower)]
    [TestCase("mixedConditioning", WorkoutObjective.AerobicConditioning)]
    [TestCase("highIntensityConditioning", WorkoutObjective.HighIntensityIntervalTraining)]
    public void Objectives_CanonicalNamesAndLegacyAliasesResolveToTheFourFocuses(string name, WorkoutObjective expected)
    {
        var result = PureWorkoutBatchArguments.Parse(["--objectives", name, "--out", "o"]);

        Assert.That(result.Error, Is.Null);
        Assert.That(result.Spec!.Objectives, Is.EqualTo(new[] { expected }));
    }

    [Test]
    public void Objectives_UnknownNameReportsAnError()
    {
        var result = PureWorkoutBatchArguments.Parse(["--objectives", "notAFocus", "--out", "o"]);

        Assert.That(result.Spec, Is.Null);
        Assert.That(result.Error, Does.Contain("Unknown value 'notAFocus'"));
    }

    [TestCase("--help")]
    [TestCase("-h")]
    public void Help_IsRecognised(string flag)
    {
        var result = PureWorkoutBatchArguments.Parse([flag]);
        Assert.That(result.ShowHelp, Is.True);
        Assert.That(result.Error, Is.Null);
    }

    [TestCase(new string[0], "--out")]
    [TestCase(new[] { "--out" }, "needs a value")]
    [TestCase(new[] { "stray" }, "Unexpected argument")]
    [TestCase(new[] { "--out", "o", "--nope", "1" }, "Unknown option")]
    [TestCase(new[] { "--out", "o", "--skills", "wizard" }, "Unknown value 'wizard'")]
    [TestCase(new[] { "--out", "o", "--rulesets", "boxing/k-1" }, "Unknown ruleset")]
    [TestCase(new[] { "--out", "o", "--rounds", "four" }, "not a whole number")]
    [TestCase(new[] { "--out", "o", "--intensity", "11" }, "intensity")]
    [TestCase(new[] { "--out", "o", "--round-minutes", "1,2" }, "single value")]
    [TestCase(new[] { "--out", "o", "--rounds", "0" }, "roundCount")]
    public void InvalidArguments_ReportAnErrorAndNoSpec(string[] args, string expectedFragment)
    {
        var result = PureWorkoutBatchArguments.Parse(args);

        Assert.That(result.Spec, Is.Null);
        Assert.That(result.ShowHelp, Is.False);
        Assert.That(result.Error, Does.Contain(expectedFragment));
    }
}
