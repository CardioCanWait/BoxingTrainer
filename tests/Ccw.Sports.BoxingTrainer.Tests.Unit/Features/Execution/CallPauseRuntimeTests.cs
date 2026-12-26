using Ccw.Sports.BoxingTrainer.Application.Features.Execution.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;
using Ccw.Sports.BoxingTrainer.Domain.Execution;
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

    /// <summary>Saves both voice preferences through their services, as the settings screen does.</summary>
    private static void SaveVoicePreferences(CommandSpacingService spacing, VoiceSpeedService voice, int spacingMilliseconds, int speedPercent)
    {
        spacing.Handle(new SaveCommandSpacingCommand(spacingMilliseconds));
        voice.Handle(new SaveVoiceSpeedCommand(speedPercent));
    }

    [TestCase(PaceDirection.Faster, 120, 500)]
    [TestCase(PaceDirection.Slower, 80, 750)]
    public async Task LiveTempo_ChangesBothSpeechAndCommandSpacing(PaceDirection direction, int pace, int gap)
    {
        var rig = ExecutionTestRig.WithCallPause(new CallPauseService(new InMemorySettings()), 600);
        var run = rig.Engine.Handle(new StartWorkoutCommand(Plan(Call("a", WorkoutPlanFixtures.Jab()),
            Call("b", WorkoutPlanFixtures.Jab(), WorkoutPlanFixtures.Cross()))));
        while (!rig.Plays("jab").Any() && !run.IsCompleted)
        {
            await rig.Pump(Tick, Tick);
        }

        Assert.That(rig.Control.Handle(new AdjustPaceCommand(direction)), Is.EqualTo(pace));
        await rig.PumpUntilDone(run, Limit, Tick);
        var jab = rig.Plays("jab").Skip(1).First();
        var cross = rig.Plays("cross").First();
        Assert.That(jab.Speed, Is.EqualTo(PureSpeechSpeed.Commands(pace)));
        Assert.That((cross.Start - jab.End!.Value).TotalMilliseconds, Is.EqualTo(gap).Within(30));
    }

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

    [Test]
    public async Task TempoSliderPreviewsDoNotRecordIntermediatePacesAndCommitOnceWhenSettled()
    {
        var rig = new ExecutionTestRig();
        var run = rig.Engine.Handle(new StartWorkoutCommand(Plan(Call("a", WorkoutPlanFixtures.Jab()),
            Call("b", WorkoutPlanFixtures.Jab()), Call("c", WorkoutPlanFixtures.Jab()))));
        while (!rig.Plays("jab").Any() && !run.IsCompleted)
        {
            await rig.Pump(Tick, Tick);
        }

        Assert.That(rig.Engine.Handle(new PreviewWorkoutPaceCommand(140)), Is.True);
        Assert.That(rig.Engine.Handle(new PreviewWorkoutPaceCommand(180)), Is.True);
        Assert.That(rig.Engine.Handle(new PreviewWorkoutPaceCommand(240)), Is.True);
        Assert.That(rig.Registry.Snapshot!.PacePercent, Is.EqualTo(240));
        Assert.That(rig.Engine.Handle(new SetWorkoutPaceCommand(240)), Is.True);

        var summary = await rig.PumpUntilDone(run, Limit, Tick);
        Assert.That(summary.PaceAdjustments.Select(adjustment => adjustment.PacePercent), Is.EqualTo(new[] { 240 }));
    }

    [Test]
    public async Task ResetSettings_RefreshesLiveRunDefaultsAndResetsTempo()
    {
        var (rig, run) = await StartDefaultResetScenarioAsync();
        Assert.That(rig.Engine.Handle(new SetWorkoutPaceCommand(100)), Is.True);
        Assert.That(rig.Registry.Snapshot!.PacePercent, Is.EqualTo(100));
        rig.SettingsRefresh.Handle(new RefreshWorkoutSettingsCommand());
        await rig.PumpUntilDone(run, Limit, Tick);
        var cross = rig.Plays("cross").Last();
        var jab = rig.Plays("jab").Last(play => play.End <= cross.Start);
        Assert.Multiple(() =>
        {
            Assert.That(cross.Speed, Is.EqualTo(PureSpeechSpeed.Commands(100, PureVoiceSpeed.DefaultPercent)));
            Assert.That((cross.Start - jab.End!.Value).TotalMilliseconds, Is.EqualTo(PureCommandSpacing.DefaultMilliseconds).Within(30));
        });
    }

    private static async Task<(ExecutionTestRig Rig, Task<WorkoutRunSummary> Run)> StartDefaultResetScenarioAsync()
    {
        var settings = new InMemorySettings();
        var spacing = new CommandSpacingService(settings);
        var voice = new VoiceSpeedService(settings);
        SaveVoicePreferences(spacing, voice, spacingMilliseconds: 600, speedPercent: 120);
        var rig = ExecutionTestRig.WithVoiceSettings(spacing, voice);
        var run = rig.Engine.Handle(new StartWorkoutCommand(Plan(Call("a", WorkoutPlanFixtures.Jab()), Call("b", WorkoutPlanFixtures.Jab(), WorkoutPlanFixtures.Cross()))));
        while (!rig.Plays("jab").Any() && !run.IsCompleted)
        {
            await rig.Pump(Tick, Tick);
        }

        rig.Control.Handle(new AdjustPaceCommand(PaceDirection.Faster));
        SaveVoicePreferences(spacing, voice, spacingMilliseconds: PureCommandSpacing.DefaultMilliseconds, speedPercent: PureVoiceSpeed.DefaultPercent);
        rig.SettingsRefresh.Handle(new RefreshWorkoutSettingsCommand());
        return (rig, run);
    }
}
