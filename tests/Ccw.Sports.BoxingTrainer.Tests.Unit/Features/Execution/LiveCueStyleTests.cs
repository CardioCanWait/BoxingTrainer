using Ccw.Sports.BoxingTrainer.Application.Features.Audio;
using Ccw.Sports.BoxingTrainer.Application.Features.Audio.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Audio.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Audio.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Execution.Commands;
using Ccw.Sports.BoxingTrainer.Domain.Audio;
using Ccw.Sports.BoxingTrainer.Domain.Execution;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Execution;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Workouts;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Support;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Execution;

/// <summary>Switching between names and numbers while a workout runs takes effect from the next command, without interrupting the set.</summary>
[TestFixture]
public sealed class LiveCueStyleTests
{
    private static readonly TimeSpan Limit = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan Pause = TimeSpan.FromMilliseconds(220);

    private static DrillPlan Call(string id, bool isFinisher = false, int seconds = 2) =>
        new(id, WorkoutObjective.Technique, DrillExecutionMode.CalledCombination, [WorkoutPlanFixtures.Jab(), WorkoutPlanFixtures.Cross()],
            TimeSpan.FromSeconds(seconds), Pause, isFinisher: isFinisher, performTime: ReferenceTimings.Lasting(3));

    private static WorkoutPlan Plan(int seconds, params DrillPlan[] drills) =>
        WorkoutPlanFixtures.Workout([WorkoutPlanFixtures.Round("r1", seconds, 0, drills)]);

    private static (ExecutionTestRig Rig, VoiceCueStyleService Style) Rig()
    {
        var style = new VoiceCueStyleService(new InMemorySettings());
        // The long exercise name stands for other speech that makes the next command wait for the voice.
        return (new ExecutionTestRig(style, new Dictionary<string, int> { ["jumping-jacks"] = 1500 }), style);
    }

    /// <summary>Occupies the voice just before the next command is due, so that command is still waiting when the style is switched.</summary>
    private static async Task SwitchWhileTheNextCommandWaits(ExecutionTestRig rig, TimeSpan untilJustBeforeIt)
    {
        await rig.Pump(untilJustBeforeIt);
        var blocker = Block(rig);
        await rig.Pump(TimeSpan.FromMilliseconds(600));
        rig.CueStyles.Handle(new ToggleCueStyleCommand());
        await rig.PumpUntilDone(blocker, Limit);
    }

    /// <summary>Occupies the voice with the long exercise name.</summary>
    private static Task<AudioCueResult> Block(ExecutionTestRig rig) =>
        rig.Audio.Handle(new EnqueueAudioCueCommand([new AudioFragmentKey(AudioFragmentCategory.Technique, "jumping-jacks")], AudioCuePriority.High), CancellationToken.None);

    private static void SlowToTheLimit(ExecutionTestRig rig)
    {
        for (var step = 0; step < 10; step++)
        {
            rig.Control.Handle(new AdjustPaceCommand(PaceDirection.Slower));
        }
    }

    private static List<string> AfterTheBlocker(ExecutionTestRig rig) => [.. Spoken(rig).SkipWhile(name => name != "jumping-jacks").Skip(1)];

    [Test]
    public async Task BetweenTwoCommands_TheEngineSleepsInsteadOfCheckingTheClockAllTheTime()
    {
        var (rig, _) = Rig();
        var run = rig.Engine.Handle(new StartWorkoutCommand(Plan(20, ReferenceTimings.TimedDrill("d", DrillExecutionMode.IndividualCommands, 20))));
        await PumpUntil(rig, () => rig.Player.Plays.Any(p => p.Key.Category == AudioFragmentCategory.Technique && p.End is not null));

        Assert.That(Spoken(rig), Has.Count.EqualTo(1), "the next command is not due yet");
        // Throws when the engine never settles because it keeps running.
        await ExecutionTestRig.Settle();
        Assert.That(rig.Clock.ScheduledTimerCount, Is.GreaterThan(0), "it waits for the next command to become due");
        await rig.PumpUntilDone(run, Limit);
    }

    [Test]
    public async Task ACommandWaitingForTheVoice_IsSpokenInTheNewStyle()
    {
        var (rig, _) = Rig();
        var run = rig.Engine.Handle(new StartWorkoutCommand(Plan(20, ReferenceTimings.TimedDrill("d", DrillExecutionMode.IndividualCommands, 20))));
        await PumpUntil(rig, () => Spoken(rig).Count >= 1);
        var interval = ReferenceTimings.TimedDrill("d", DrillExecutionMode.IndividualCommands, 20).CommandInterval;

        await SwitchWhileTheNextCommandWaits(rig, interval - TimeSpan.FromMilliseconds(300));
        await rig.PumpUntilDone(run, Limit);

        Assert.That(AfterTheBlocker(rig), Is.Not.Empty.And.All.StartsWith("number-"));
        Assert.That(AfterTheBlocker(rig)[0], Is.EqualTo("number-2"), "the waiting command is spoken, not skipped");
    }

    [Test]
    public async Task ACommandDroppedAsLate_IsNotSpokenAgainWhenTheStyleIsSwitched()
    {
        var drill = ReferenceTimings.TimedDrill("d", DrillExecutionMode.IndividualCommands, 30);
        var interval = drill.CommandInterval;
        var rig = new ExecutionTestRig(new VoiceCueStyleService(new InMemorySettings()),
            new Dictionary<string, int> { ["jumping-jacks"] = (int)(interval.TotalMilliseconds * 1.2) });
        var run = rig.Engine.Handle(new StartWorkoutCommand(Plan(30, drill)));
        await PumpUntil(rig, () => Spoken(rig).Count >= 1);
        await rig.Pump(interval - TimeSpan.FromMilliseconds(300));
        var blocker = Block(rig);
        await rig.Pump(TimeSpan.FromMilliseconds(600));
        // A slower pace puts the next command off, so the late one is dropped before the next is due.
        SlowToTheLimit(rig);
        await rig.PumpUntilDone(blocker, Limit);
        await rig.Pump(TimeSpan.FromMilliseconds(100));
        rig.CueStyles.Handle(new ToggleCueStyleCommand());
        await rig.PumpUntilDone(run, Limit);

        Assert.That(AfterTheBlocker(rig)[0], Is.EqualTo("number-1"), "the late second command is gone; the third one follows");
    }

    [Test]
    public async Task ACallWaitingForTheVoice_IsSpokenInTheNewStyle()
    {
        var (rig, _) = Rig();
        var run = rig.Engine.Handle(new StartWorkoutCommand(Plan(20, Call("a"), Call("b"))));
        await PumpUntil(rig, () => rig.Plays("cross").Any());

        // The first call ends 400 ms after its last move starts; the next one follows three seconds later.
        await SwitchWhileTheNextCommandWaits(rig, TimeSpan.FromMilliseconds(3000));
        await rig.PumpUntilDone(run, Limit);

        Assert.That(AfterTheBlocker(rig).Take(2), Is.EqualTo(new[] { "number-1", "number-2" }));
    }

    [Test]
    public async Task ACallWaitingForTheVoice_IsSpokenAtTheNewPace()
    {
        var (rig, _) = Rig();
        var run = rig.Engine.Handle(new StartWorkoutCommand(Plan(20, Call("a"), Call("b"))));
        await PumpUntil(rig, () => rig.Plays("cross").Any());
        var blocker = Block(rig);
        await rig.Pump(TimeSpan.FromMilliseconds(600));

        for (var step = 0; step < 4; step++)
        {
            rig.Control.Handle(new AdjustPaceCommand(PaceDirection.Faster));
        }

        await rig.PumpUntilDone(blocker, Limit);
        await rig.PumpUntilDone(run, Limit);

        var first = rig.Plays("jab").ElementAt(1);
        var second = rig.Plays("cross").ElementAt(1);
        Assert.Multiple(() =>
        {
            Assert.That(first.Speed, Is.EqualTo(PureSpeechSpeed.Commands(180)), "the first strike uses the pace selected while the cue waited");
            Assert.That(second.Speed, Is.EqualTo(PureSpeechSpeed.Commands(180)), "the next strike keeps the same waiting-call pace");
            Assert.That(second.Start, Is.GreaterThanOrEqualTo(first.End!.Value), "the recordings do not overlap");
            Assert.That(second.Start - first.End.Value, Is.LessThanOrEqualTo(TimeSpan.FromMilliseconds(10)), "the waiting call uses the no-gap floor");
        });
    }

    [Test]
    public async Task TheLastFinisherCall_UsesNumbersToo()
    {
        var (rig, _) = Rig();
        var finisher = new DrillPlan("finisher", WorkoutObjective.Technique, DrillExecutionMode.CalledCombination,
            [WorkoutPlanFixtures.Jab(), WorkoutPlanFixtures.Cross(), WorkoutPlanFixtures.RearLowKick()],
            TimeSpan.FromSeconds(30), Pause, isFinisher: true, performTime: ReferenceTimings.Lasting(2));
        var run = rig.Engine.Handle(new StartWorkoutCommand(Plan(30, finisher)));
        await PumpUntil(rig, () => rig.Plays("right-low-kick").Any());

        rig.CueStyles.Handle(new ToggleCueStyleCommand());
        await rig.PumpUntilDone(run, Limit);

        Assert.That(Spoken(rig).TakeLast(3), Is.EqualTo(new[] { "number-1", "number-2", "right-low-kick" }));
    }

    [Test]
    public void OverlappingSwitches_LeaveTheSavedAndTheReturnedStylesInStep()
    {
        var (rig, style) = Rig();

        var results = new System.Collections.Concurrent.ConcurrentBag<TechniqueCueStyle>();
        Parallel.For(0, 200, _ => results.Add(rig.CueStyles.Handle(new ToggleCueStyleCommand())));

        Assert.That(results.Count(r => r == TechniqueCueStyle.Numbers), Is.EqualTo(100), "every switch takes effect");
        Assert.That(style.Handle(new GetVoiceCueStyleQuery()), Is.EqualTo(TechniqueCueStyle.Names));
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
        var run = rig.Engine.Handle(new StartWorkoutCommand(Plan(20, ReferenceTimings.TimedDrill("d", DrillExecutionMode.IndividualCommands, 20))));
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
        await rig.Pump(TimeSpan.FromMilliseconds(500));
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
