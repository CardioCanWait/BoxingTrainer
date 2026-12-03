using Ccw.Sports.BoxingTrainer.Application.Features.Execution.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services;
using Ccw.Sports.BoxingTrainer.Domain.Audio;
using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Workouts;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Support;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Execution;

/// <summary>The talk about how the workout works, told in the quiet parts of the warm-up exercises, on a virtual clock with 400 ms fragments.</summary>
[TestFixture]
public sealed class WarmUpExplanationRuntimeTests
{
    private static readonly TimeSpan Limit = TimeSpan.FromMinutes(10);
    private static readonly string[] Parts = [.. PureWarmUpExplanation.Parts(FighterStance.Orthodox).Select(k => k.Name)];

    private static DrillPlan Exercise(string id) =>
        new(id, WorkoutObjective.Technique, DrillExecutionMode.Conditioning, [new TechniqueCall("jumping-jacks", TechniqueCategory.WarmUp)],
            TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(30));

    private static WorkoutPlan Plan(int exercises = 3, DrillPlan? roundDrill = null) =>
        WorkoutPlanFixtures.Workout(
            [WorkoutPlanFixtures.Round("r1", 30, 0, roundDrill ?? WorkoutPlanFixtures.CalledDrill("r1-d"))],
            warmUp: WorkoutPlanFixtures.Round("w", exercises * 33, 0, [.. Enumerable.Range(1, exercises).Select(i => Exercise($"w-d{i}"))]));

    private static async Task<ExecutionTestRig> RunAsync(ExecutionTestRig rig, WorkoutPlan plan)
    {
        await rig.PumpUntilDone(rig.Engine.Handle(new StartWorkoutCommand(plan)), Limit);
        return rig;
    }

    private static string[] Told(ExecutionTestRig rig) => [.. rig.Player.Plays.Select(p => p.Key.Name).Where(n => n.StartsWith("explain-", StringComparison.Ordinal))];

    private static string[] TimeCallsInTheWarmUp(ExecutionTestRig rig) =>
    [
        .. rig.Player.Plays.Where(p => p.Start < rig.Plays("round-start").First().Start && p.Key.Name is "twenty-seconds-left" or "ten-seconds-left")
            .Select(p => p.Key.Name),
    ];

    private static double Seconds(ExecutionTestRig rig, string name, int occurrence = 0) => rig.Plays(name).ElementAt(occurrence).Start.TotalSeconds;

    [Test]
    public async Task EachExercise_CarriesTwoPartsInOrderAndEndsWithAlmostThere()
    {
        var rig = await RunAsync(ExecutionTestRig.WithWarmUpExplanation(), Plan());

        Assert.Multiple(() =>
        {
            Assert.That(Told(rig), Is.EqualTo(Parts.Take(6)));
            Assert.That(Seconds(rig, Parts[0]) - Seconds(rig, "thirty-seconds-start"), Is.EqualTo(0.4 + 1.5).Within(0.3));
            Assert.That(Seconds(rig, Parts[1]) - Seconds(rig, Parts[0]), Is.EqualTo(0.4 + 3).Within(0.3));
            Assert.That(rig.Plays("almost-there").Count(), Is.EqualTo(3));
            Assert.That(Seconds(rig, "almost-there") - Seconds(rig, "thirty-seconds-start"), Is.EqualTo(0.4 + 25).Within(0.5));
            Assert.That(TimeCallsInTheWarmUp(rig), Is.Empty);
            Assert.That(rig.Player.OverlapDetected, Is.False);
        });
    }

    [Test]
    public async Task APartThatCannotEndBeforeAlmostThere_WaitsForTheNextExercise()
    {
        var rig = await RunAsync(ExecutionTestRig.WithWarmUpExplanation(new Dictionary<string, int> { [Parts[1]] = 22000 }), Plan(2));

        Assert.Multiple(() =>
        {
            Assert.That(Told(rig), Is.EqualTo(Parts.Take(2)));
            Assert.That(Seconds(rig, Parts[1]), Is.GreaterThan(Seconds(rig, "thirty-seconds-start", 1)));
            Assert.That(rig.Player.OverlapDetected, Is.False);
        });
    }

    [Test]
    public async Task SwitchedOff_TheWarmUpKeepsItsTimeCalls()
    {
        var settings = new InMemorySettings();
        var explanation = new WarmUpExplanationService(settings);
        explanation.Handle(new SaveWarmUpExplanationCommand(false));

        var rig = await RunAsync(ExecutionTestRig.WithWarmUpExplanation(explanation: explanation), Plan(1));

        Assert.Multiple(() =>
        {
            Assert.That(explanation.Handle(new GetWarmUpExplanationQuery()), Is.False);
            Assert.That(Told(rig), Is.Empty);
            Assert.That(rig.Plays("almost-there"), Is.Empty);
            Assert.That(TimeCallsInTheWarmUp(rig), Is.Not.Empty);
        });
    }

    [Test]
    public void TheSetting_IsOnUntilSwitchedOff() =>
        Assert.That(new WarmUpExplanationService(new InMemorySettings()).Handle(new GetWarmUpExplanationQuery()), Is.True);

    [Test]
    public async Task AWorkoutWithoutCalledCombinations_IsNotExplained()
    {
        var rig = await RunAsync(ExecutionTestRig.WithWarmUpExplanation(), Plan(1, WorkoutPlanFixtures.Drill("r1-d", seconds: 20)));

        Assert.That(Told(rig), Is.Empty);
    }

    [Test]
    public async Task ARecordingTheVoiceLacks_SkipsTheExplanation()
    {
        var rig = await RunAsync(ExecutionTestRig.WithWarmUpExplanation(missing: Parts[0]), Plan(1));

        Assert.Multiple(() =>
        {
            Assert.That(Told(rig), Is.Empty);
            Assert.That(TimeCallsInTheWarmUp(rig), Is.Not.Empty);
        });
    }

    [Test]
    public async Task APartCutOffByAPause_IsSaidAgain()
    {
        var rig = ExecutionTestRig.WithWarmUpExplanation(new Dictionary<string, int> { [Parts[0]] = 4000 });
        var run = rig.Engine.Handle(new StartWorkoutCommand(Plan(1)));
        while (!rig.Plays(Parts[0]).Any())
        {
            await rig.Pump(TimeSpan.FromMilliseconds(100));
        }

        rig.Control.Handle(new PauseWorkoutCommand());
        await rig.Pump(TimeSpan.FromSeconds(5));
        rig.Control.Handle(new ResumeWorkoutCommand());
        await rig.PumpUntilDone(run, Limit);

        Assert.That(Told(rig), Is.EqualTo(new[] { Parts[0], Parts[0], Parts[1] }));
    }

    [Test]
    public async Task APartCutOffByASkippedExercise_IsToldInTheNextOne()
    {
        var rig = ExecutionTestRig.WithWarmUpExplanation(new Dictionary<string, int> { [Parts[0]] = 4000 });
        var run = rig.Engine.Handle(new StartWorkoutCommand(Plan(2)));
        while (!rig.Plays(Parts[0]).Any())
        {
            await rig.Pump(TimeSpan.FromMilliseconds(100));
        }

        rig.Control.Handle(new SkipDrillCommand());
        await rig.PumpUntilDone(run, Limit);

        Assert.That(Told(rig), Is.EqualTo(new[] { Parts[0], Parts[0], Parts[1] }));
    }

    [Test]
    public async Task ASkippedWarmUp_SaysNothingMore()
    {
        var rig = ExecutionTestRig.WithWarmUpExplanation();
        var run = rig.Engine.Handle(new StartWorkoutCommand(Plan()));
        while (!rig.Plays(Parts[0]).Any())
        {
            await rig.Pump(TimeSpan.FromMilliseconds(100));
        }

        rig.Control.Handle(new SkipBlockCommand());
        await rig.PumpUntilDone(run, Limit);

        Assert.Multiple(() =>
        {
            Assert.That(Told(rig), Is.EqualTo(Parts.Take(1)));
            Assert.That(rig.Plays("almost-there"), Is.Empty);
        });
    }
}
