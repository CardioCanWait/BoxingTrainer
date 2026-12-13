using Ccw.Sports.BoxingTrainer.Application.Features.Execution.Commands;
using Ccw.Sports.BoxingTrainer.Domain.Audio;
using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Workouts;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Execution;

/// <summary>Checks that saved workouts containing the removed stance command keep their valid cues and do not reserve empty exercise or finisher time.</summary>
[TestFixture]
public sealed class LegacyWorkoutCueCompatibilityTests
{
    private static readonly TimeSpan Limit = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan LegacyCommandInterval = TimeSpan.FromMilliseconds(460);

    private static WorkoutPlan Plan(int seconds, params DrillPlan[] drills) =>
        WorkoutPlanFixtures.Workout([WorkoutPlanFixtures.Round("r1", seconds, 0, drills)]);

    private static DrillPlan Call(string id, params TechniqueCall[] techniques) =>
        new(id, WorkoutObjective.Technique, DrillExecutionMode.CalledCombination,
            techniques.Length == 0 ? [WorkoutPlanFixtures.Jab(), WorkoutPlanFixtures.Cross()] : techniques,
            TimeSpan.FromSeconds(10), LegacyCommandInterval, performTime: TimeSpan.FromSeconds(3));

    [TestCase(DrillExecutionMode.IndividualCommands)]
    [TestCase(DrillExecutionMode.ContinuousSequence)]
    [TestCase(DrillExecutionMode.CoachPacedRepetition)]
    [TestCase(DrillExecutionMode.TimedSelfPacedRepetition)]
    [TestCase(DrillExecutionMode.Conditioning)]
    public async Task LegacyStanceSwitchOnlyDrillsInEveryModeCompleteWithoutAudio(DrillExecutionMode mode)
    {
        var rig = new ExecutionTestRig();
        var legacy = new DrillPlan("legacy", WorkoutObjective.Technique, mode,
            [new TechniqueCall("switch-stance", TechniqueCategory.Footwork)],
            TimeSpan.FromSeconds(15), TimeSpan.FromSeconds(2),
            mode == DrillExecutionMode.CoachPacedRepetition ? TimeSpan.FromSeconds(6) : null);

        var summary = await rig.PumpUntilDone(rig.Engine.Handle(new StartWorkoutCommand(Plan(15, legacy))), Limit);

        Assert.Multiple(() =>
        {
            Assert.That(rig.Player.Plays.Any(p => p.Key.Name == "switch-stance"), Is.False);
            Assert.That(summary.TrainingElapsed.TotalSeconds, Is.EqualTo(15).Within(0.25));
        });
    }

    [Test]
    public async Task LegacyEmptyConditioningDoesNotSpeakItsCountdown()
    {
        var rig = new ExecutionTestRig();
        var empty = new DrillPlan("legacy-conditioning", WorkoutObjective.Technique, DrillExecutionMode.Conditioning,
            [new TechniqueCall("switch-stance", TechniqueCategory.Footwork)], TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(2));

        await rig.PumpUntilDone(rig.Engine.Handle(new StartWorkoutCommand(Plan(30, empty))), Limit);

        Assert.Multiple(() =>
        {
            Assert.That(rig.Player.Plays.Any(p => p.Key.Name is "thirty-seconds-start" or "twenty-seconds-left" or "ten-seconds-left"), Is.False);
            Assert.That(rig.Player.Plays.Any(p => p.Key.Category == AudioFragmentCategory.Technique), Is.False);
        });
    }

    [Test]
    public async Task LegacyEmptyCalledCombinationDoesNotSuppressPlayableConditioning()
    {
        var rig = new ExecutionTestRig();
        var emptyCall = new DrillPlan("legacy-empty-call", WorkoutObjective.Technique, DrillExecutionMode.CalledCombination,
            [new TechniqueCall("switch-stance", TechniqueCategory.Footwork)], TimeSpan.FromSeconds(10), LegacyCommandInterval,
            performTime: TimeSpan.FromSeconds(3));
        var conditioning = new DrillPlan("conditioning", WorkoutObjective.Technique, DrillExecutionMode.Conditioning,
            [new TechniqueCall("jumping-jacks", TechniqueCategory.Conditioning)], TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(2));

        await rig.PumpUntilDone(rig.Engine.Handle(new StartWorkoutCommand(Plan(40, emptyCall, conditioning))), Limit);

        Assert.Multiple(() =>
        {
            Assert.That(rig.Player.Plays.Any(p => p.Key.Name == "jumping-jacks"), Is.True);
            Assert.That(rig.Player.Plays.Any(p => p.Key.Name == "switch-stance"), Is.False);
            Assert.That(rig.Player.OverlapDetected, Is.False);
        });
    }

    [Test]
    public async Task MixedLegacyCalledCombinationSkipsRemovedTechniqueAndPreservesOrder()
    {
        var rig = new ExecutionTestRig();
        var legacy = Call("legacy-mixed", WorkoutPlanFixtures.Jab(),
            new TechniqueCall("switch-stance", TechniqueCategory.Footwork), WorkoutPlanFixtures.Cross());

        await rig.PumpUntilDone(rig.Engine.Handle(new StartWorkoutCommand(Plan(15, legacy))), Limit);

        var spoken = rig.Player.Plays.Where(p => p.Key.Category == AudioFragmentCategory.Technique).Select(p => p.Key.Name).ToArray();
        Assert.Multiple(() =>
        {
            Assert.That(spoken.Take(4), Is.EqualTo(new[] { "jab", "cross", "jab", "cross" }));
            Assert.That(spoken, Does.Not.Contain("switch-stance"));
            Assert.That(rig.Player.OverlapDetected, Is.False);
        });
    }

    [Test]
    public async Task LegacyEmptyFinisherDoesNotReserveTimeOrAnnounceFinisher()
    {
        var rig = new ExecutionTestRig();
        var legacyFinisher = new DrillPlan("legacy-finisher", WorkoutObjective.Technique, DrillExecutionMode.CalledCombination,
            [new TechniqueCall("switch-stance", TechniqueCategory.Footwork)], TimeSpan.FromSeconds(30), LegacyCommandInterval,
            isFinisher: true, performTime: TimeSpan.FromSeconds(3));

        await rig.PumpUntilDone(rig.Engine.Handle(new StartWorkoutCommand(Plan(40, Call("valid-before"), legacyFinisher))), Limit);

        Assert.Multiple(() =>
        {
            Assert.That(rig.Plays("finisher"), Is.Empty, "an empty saved finisher is not announced");
            Assert.That(rig.Plays("jab").Any(play => play.Start > TimeSpan.FromSeconds(30)), Is.True,
                "valid calls continue through the legacy finisher's unused window");
            Assert.That(rig.Player.Plays.Any(p => p.Key.Name == "switch-stance"), Is.False);
        });
    }
}
