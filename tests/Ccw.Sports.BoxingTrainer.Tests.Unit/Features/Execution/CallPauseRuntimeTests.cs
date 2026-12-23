using Ccw.Sports.BoxingTrainer.Application.Features.Execution.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Execution;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Workouts;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Support;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Execution;

/// <summary>The silence the running workout leaves after a called combination follows the saved settings.</summary>
[TestFixture]
public sealed class CallPauseRuntimeTests
{
    private static readonly TimeSpan Limit = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan Tick = TimeSpan.FromMilliseconds(10);

    private static DrillPlan Call(string id, params TechniqueCall[] moves) =>
        new(id, WorkoutObjective.Technique, DrillExecutionMode.CalledCombination, moves,
            TimeSpan.FromSeconds(2), TimeSpan.Zero, performTime: TimeSpan.FromSeconds(1));

    private static WorkoutPlan Plan(params DrillPlan[] drills) => WorkoutPlanFixtures.Workout([WorkoutPlanFixtures.Round("r1", 30, 0, drills)]);

    [TestCase(0, 1.0, 1.3)]
    [TestCase(500, 1.5, 1.8)]
    public async Task Silence_GrowsWithTheCombinationAndKeepsThePauseBetweenCommands(int spacing, double afterOne, double afterTwo)
    {
        var rig = ExecutionTestRig.WithCallPause(new CallPauseService(new InMemorySettings()), spacing);
        var plan = Plan(Call("a", WorkoutPlanFixtures.Jab()), Call("b", WorkoutPlanFixtures.Jab(), WorkoutPlanFixtures.Cross()), Call("c", WorkoutPlanFixtures.Jab()));

        await rig.PumpUntilDone(rig.Engine.Handle(new StartWorkoutCommand(plan)), Limit, Tick);

        var jabs = rig.Plays("jab").ToArray();
        var cross = rig.Plays("cross").First();
        Assert.Multiple(() =>
        {
            Assert.That((jabs[1].Start - jabs[0].End!.Value).TotalSeconds, Is.EqualTo(afterOne).Within(0.03));
            Assert.That((jabs[2].Start - cross.End!.Value).TotalSeconds, Is.EqualTo(afterTwo).Within(0.03));
        });
    }

    [Test]
    public async Task Silence_WithThePauseBetweenCommands_NeverExceedsTheLongestWait()
    {
        var pause = new CallPauseService(new InMemorySettings());
        pause.Handle(new SaveCallPauseBaseCommand(CallPause.MaximumBaseMilliseconds));
        pause.Handle(new SaveCallPausePerStrikeCommand(CallPause.MaximumPerStrikeMilliseconds));
        var rig = ExecutionTestRig.WithCallPause(pause, 1000);
        var six = Enumerable.Repeat(WorkoutPlanFixtures.Jab(), 6).ToArray();

        await rig.PumpUntilDone(rig.Engine.Handle(new StartWorkoutCommand(Plan(Call("a", six), Call("b", six)))), Limit, Tick);

        var jabs = rig.Plays("jab").ToArray();
        Assert.That((jabs[6].Start - jabs[5].End!.Value).TotalSeconds, Is.EqualTo(CallPause.Longest.TotalSeconds).Within(0.03));
    }

    [Test]
    public async Task ChangedPause_AppliesToTheRunningWorkout()
    {
        var pause = new CallPauseService(new InMemorySettings());
        var rig = ExecutionTestRig.WithCallPause(pause);
        var run = rig.Engine.Handle(new StartWorkoutCommand(Plan(
            Call("a", WorkoutPlanFixtures.Jab()), Call("b", WorkoutPlanFixtures.Jab()), Call("c", WorkoutPlanFixtures.Jab()))));
        while (!rig.Plays("jab").Any() && !run.IsCompleted)
        {
            await rig.Pump(Tick, Tick);
        }

        pause.Handle(new SaveCallPauseBaseCommand(2000));
        rig.SettingsRefresh.Handle(new RefreshWorkoutSettingsCommand());
        await rig.PumpUntilDone(run, Limit, Tick);

        var jabs = rig.Plays("jab").ToArray();
        Assert.That((jabs[1].Start - jabs[0].End!.Value).TotalSeconds, Is.EqualTo(2).Within(0.03));
    }
}
