using Ccw.Sports.BoxingTrainer.Application.Features.Execution.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Execution;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Workouts;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Support;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Execution;

/// <summary>The saved voice speed is spoken at, and a change made while the workout runs (through the settings opened from the workout screen) applies from the next command.</summary>
[TestFixture]
public sealed class LiveVoiceSettingsTests
{
    private const string ManualOnlyCategory = "ManualOnly";
    private static readonly TimeSpan Limit = TimeSpan.FromMinutes(5);

    private static DrillPlan Call(string id) =>
        new(id, WorkoutObjective.Technique, DrillExecutionMode.CalledCombination, [WorkoutPlanFixtures.Jab(), WorkoutPlanFixtures.Cross()],
            TimeSpan.FromSeconds(2), ReferenceTimings.MovePauseHeardAs(460), performTime: ReferenceTimings.Lasting(3));

    private static WorkoutPlan Plan(params DrillPlan[] drills) => WorkoutPlanFixtures.Workout([WorkoutPlanFixtures.Round("r1", 12, 0, drills)]);

    private static WorkoutPlan TwoRoundPlan() => WorkoutPlanFixtures.Workout([
        WorkoutPlanFixtures.Round("r1", 12, 0, Call("a")),
        WorkoutPlanFixtures.Round("r2", 12, 0, Call("b")),
    ]);

    private static (ExecutionTestRig Rig, CommandSpacingService Spacing, VoiceSpeedService Speed) Open(int voiceSpeed)
    {
        var spacing = new CommandSpacingService(new InMemorySettings());
        var speed = new VoiceSpeedService(new InMemorySettings());
        speed.Handle(new SaveVoiceSpeedCommand(voiceSpeed));
        return (ExecutionTestRig.WithVoiceSettings(spacing, speed), spacing, speed);
    }

    [Category(ManualOnlyCategory)]
    [Test]
    public async Task SavedVoiceSpeed_IsAppliedToEveryCommandOfTheRun()
    {
        var (rig, _, _) = Open(130);

        await rig.PumpUntilDone(rig.Engine.Handle(new StartWorkoutCommand(Plan(Call("a")))), Limit, TimeSpan.FromMilliseconds(10));

        var expected = PureSpeechSpeed.Commands(100, 130);
        Assert.Multiple(() =>
        {
            Assert.That(rig.Plays("jab").First().Speed, Is.EqualTo(expected));
            Assert.That(rig.Plays("cross").First().Speed, Is.EqualTo(expected));
            Assert.That(expected, Is.GreaterThan(PureSpeechSpeed.Commands(100)));
        });
    }

    [Category(ManualOnlyCategory)]
    [Test]
    public async Task DefaultVoiceSpeed_IsAppliedToCommandsAndOtherCues()
    {
        var spacing = new CommandSpacingService(new InMemorySettings());
        var speed = new VoiceSpeedService(new InMemorySettings());
        var rig = ExecutionTestRig.WithVoiceSettings(spacing, speed);

        await rig.PumpUntilDone(rig.Engine.Handle(new StartWorkoutCommand(Plan(Call("a")))), Limit, TimeSpan.FromMilliseconds(10));

        var otherCue = rig.Player.Plays.First(play => play.Key.Name == "get-ready");
        Assert.Multiple(() =>
        {
            Assert.That(speed.Handle(new Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Queries.GetVoiceSpeedQuery()), Is.EqualTo(110));
            Assert.That(rig.Plays("jab").First().Speed, Is.EqualTo(PureSpeechSpeed.Commands(100, 110)));
            Assert.That(otherCue.Speed, Is.EqualTo(PureSpeechSpeed.OtherCues(110)));
        });
    }

    [Category(ManualOnlyCategory)]
    [Test]
    public async Task OtherCuesUseTenPointsBelowVoiceSpeed_AndRefreshForTheNextRound()
    {
        var (rig, spacing, speed) = Open(130);
        var run = rig.Engine.Handle(new StartWorkoutCommand(TwoRoundPlan()));
        while (!rig.Plays("jab").Any())
        {
            await rig.Pump(TimeSpan.FromMilliseconds(10), TimeSpan.FromMilliseconds(10));
        }

        speed.Handle(new SaveVoiceSpeedCommand(135));
        var applied = rig.SettingsRefresh.Handle(new RefreshWorkoutSettingsCommand());
        await rig.PumpUntilDone(run, Limit, TimeSpan.FromMilliseconds(10));

        Assert.Multiple(() =>
        {
            Assert.That(applied, Is.True);
            Assert.That(rig.Plays("round-start").Single().Speed, Is.EqualTo(PureSpeechSpeed.OtherCues(130)));
            Assert.That(rig.Plays("last-round").Single().Speed, Is.EqualTo(PureSpeechSpeed.OtherCues(135)));
            Assert.That(rig.Plays("jab").First().Speed, Is.EqualTo(PureSpeechSpeed.Commands(100, 130)));
        });
    }

    [Category(ManualOnlyCategory)]
    [Test]
    public async Task TestRigExplicitMinimumSpeed_KeepsCommandsAtNormalSpeed()
    {
        var rig = new ExecutionTestRig();

        await rig.PumpUntilDone(rig.Engine.Handle(new StartWorkoutCommand(Plan(Call("a")))), Limit, TimeSpan.FromMilliseconds(10));

        Assert.That(rig.Plays("jab").First().Speed, Is.EqualTo(PureSpeechSpeed.Commands(100)));
    }

    [Category(ManualOnlyCategory)]
    [Test]
    public async Task ChangedSettings_AreAppliedFromTheNextCommand()
    {
        var (rig, spacing, speed) = Open(100);
        var run = rig.Engine.Handle(new StartWorkoutCommand(Plan(Call("a"), Call("b"), Call("c"))));
        while (!rig.Plays("jab").Any())
        {
            await rig.Pump(TimeSpan.FromMilliseconds(10), TimeSpan.FromMilliseconds(10));
        }

        speed.Handle(new SaveVoiceSpeedCommand(135));
        spacing.Handle(new SaveCommandSpacingCommand(300));
        var applied = rig.SettingsRefresh.Handle(new RefreshWorkoutSettingsCommand());
        await rig.PumpUntilDone(run, Limit, TimeSpan.FromMilliseconds(10));

        var jabs = rig.Plays("jab").ToArray();
        Assert.Multiple(() =>
        {
            Assert.That(applied, Is.True);
            Assert.That(jabs[0].Speed, Is.EqualTo(PureSpeechSpeed.Commands(100)), "the command being spoken keeps the speed it started with");
            Assert.That(jabs[^1].Speed, Is.EqualTo(PureSpeechSpeed.Commands(100, 135)), "later commands use the new speed");
            Assert.That(jabs, Has.Length.GreaterThan(1));
        });
    }

    [Test]
    public async Task Refresh_WithoutARunningWorkout_DoesNothing()
    {
        var (rig, _, _) = Open(100);

        Assert.That(rig.SettingsRefresh.Handle(new RefreshWorkoutSettingsCommand()), Is.False);
        await Task.CompletedTask;
    }
}
