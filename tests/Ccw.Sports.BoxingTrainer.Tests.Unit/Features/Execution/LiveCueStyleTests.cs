using Ccw.Sports.BoxingTrainer.Application.Features.Audio.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Audio.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Execution.Commands;
using Ccw.Sports.BoxingTrainer.Domain.Audio;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Workouts;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Support;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Execution;

/// <summary>Switching between names and numbers while a workout runs takes effect from the next command, without interrupting the set.</summary>
[TestFixture]
public sealed class LiveCueStyleTests
{
    private static readonly TimeSpan Limit = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan Pause = TimeSpan.FromMilliseconds(400);

    private static DrillPlan Call(string id, bool isFinisher = false, int seconds = 2) =>
        new(id, WorkoutObjective.Technique, DrillExecutionMode.CalledCombination, [WorkoutPlanFixtures.Jab(), WorkoutPlanFixtures.Cross()],
            TimeSpan.FromSeconds(seconds), Pause, isFinisher: isFinisher, performTime: TimeSpan.FromSeconds(3));

    private static WorkoutPlan Plan(int seconds, params DrillPlan[] drills) =>
        WorkoutPlanFixtures.Workout([WorkoutPlanFixtures.Round("r1", seconds, 0, drills)]);

    private static (ExecutionTestRig Rig, VoiceCueStyleService Style) Rig()
    {
        var style = new VoiceCueStyleService(new InMemorySettings());
        return (new ExecutionTestRig(style), style);
    }

    private static async Task PumpUntil(ExecutionTestRig rig, Func<bool> condition)
    {
        for (var i = 0; i < 1000 && !condition(); i++)
        {
            await rig.Pump(TimeSpan.FromMilliseconds(100));
        }

        Assert.That(condition(), Is.True, "the expected moment never came");
    }

    private static List<string> Spoken(ExecutionTestRig rig) =>
        [.. rig.Player.Plays.Where(p => p.Key.Category == AudioFragmentCategory.Technique).Select(p => p.Key.Name)];

    [Test]
    public async Task IndividualCommands_UseNumbersFromTheNextCommand()
    {
        var (rig, style) = Rig();
        var run = rig.Engine.Handle(new StartWorkoutCommand(Plan(20, WorkoutPlanFixtures.Drill("d", DrillExecutionMode.IndividualCommands, 20))));
        await PumpUntil(rig, () => Spoken(rig).Count >= 1);
        var before = Spoken(rig).Count;

        var changed = rig.CueStyles.Handle(new ToggleCueStyleCommand());
        await rig.PumpUntilDone(run, Limit);

        var after = Spoken(rig).Skip(before).ToList();
        Assert.Multiple(() =>
        {
            Assert.That(changed, Is.EqualTo(TechniqueCueStyle.Numbers));
            Assert.That(style.Handle(new GetVoiceCueStyleQuery()), Is.EqualTo(TechniqueCueStyle.Numbers), "the choice is saved");
            Assert.That(rig.Snapshots[^1].CueStyle, Is.EqualTo(TechniqueCueStyle.Numbers));
            Assert.That(Spoken(rig).Take(before), Has.None.StartsWith("number-"));
            Assert.That(after, Is.Not.Empty.And.All.StartsWith("number-"));
        });
    }

    [Test]
    public async Task RepeatingFinisher_UsesNumbersFromTheNextCall()
    {
        var (rig, _) = Rig();
        var run = rig.Engine.Handle(new StartWorkoutCommand(Plan(30, Call("finisher", isFinisher: true, seconds: 30))));
        await PumpUntil(rig, () => rig.Plays("cross").Any());
        var before = Spoken(rig).Count;

        rig.CueStyles.Handle(new ToggleCueStyleCommand());
        await rig.PumpUntilDone(run, Limit);

        Assert.That(Spoken(rig).Skip(before), Is.Not.Empty.And.All.StartsWith("number-"));
    }

    [Test]
    public async Task SwitchingWhilePaused_AppliesAfterResumeWithoutAddingOrLosingACall()
    {
        var plan = Plan(20, Call("a"), Call("b"), Call("c"));
        var (untouched, _) = Rig();
        await untouched.PumpUntilDone(untouched.Engine.Handle(new StartWorkoutCommand(plan)), Limit);
        var (rig, _) = Rig();

        var elapsed = await RunSwitchingInAPause(rig, plan);

        Assert.Multiple(() =>
        {
            Assert.That(Spoken(rig), Has.Count.EqualTo(Spoken(untouched).Count));
            Assert.That(Spoken(rig).Skip(2), Is.All.StartsWith("number-"));
            Assert.That(elapsed.TotalSeconds, Is.EqualTo(20).Within(0.25));
        });
    }

    /// <summary>Pauses after the first call, switches, checks that the switch moved nothing and finishes the workout; returns the training time.</summary>
    private static async Task<TimeSpan> RunSwitchingInAPause(ExecutionTestRig rig, WorkoutPlan plan)
    {
        var run = rig.Engine.Handle(new StartWorkoutCommand(plan));
        await PumpUntil(rig, () => rig.Plays("cross").Any());
        await rig.Pump(TimeSpan.FromSeconds(1));
        rig.Control.Handle(new PauseWorkoutCommand());
        var paused = rig.Engine.Snapshot!;

        rig.CueStyles.Handle(new ToggleCueStyleCommand());

        Assert.That(rig.Engine.Snapshot, Is.EqualTo(paused with { CueStyle = TechniqueCueStyle.Numbers }));
        rig.Control.Handle(new ResumeWorkoutCommand());
        return (await rig.PumpUntilDone(run, Limit)).TrainingElapsed;
    }

    [Test]
    public void WithoutARunningWorkout_OnlyTheSavedChoiceChanges()
    {
        var (rig, style) = Rig();

        Assert.That(rig.CueStyles.Handle(new ToggleCueStyleCommand()), Is.EqualTo(TechniqueCueStyle.Numbers));
        Assert.That(rig.CueStyles.Handle(new ToggleCueStyleCommand()), Is.EqualTo(TechniqueCueStyle.Names));
        Assert.That(style.Handle(new GetVoiceCueStyleQuery()), Is.EqualTo(TechniqueCueStyle.Names));
        Assert.That(rig.Engine.Snapshot, Is.Null);
    }

    [TestCase("jab", 1)]
    [TestCase("cross", 2)]
    [TestCase("rear-uppercut", 6)]
    [TestCase("lead-teep", null)]
    public void StandardPunchNumbers(string techniqueId, int? expected) =>
        Assert.That(PureSpokenTechniques.NumberFor(techniqueId), Is.EqualTo(expected));
}
