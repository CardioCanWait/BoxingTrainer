using Ccw.Sports.BoxingTrainer.Application.Features.Audio.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Execution.Commands;
using Ccw.Sports.BoxingTrainer.Domain.Audio;
using Ccw.Sports.BoxingTrainer.Domain.Execution;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Workouts;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Execution;

/// <summary>The spoken confirmation of Slower/Faster, skipping a drill and the audio session held around a run, on a virtual clock.</summary>
[TestFixture]
public sealed class WorkoutLiveControlTests
{
    private static readonly TimeSpan Limit = TimeSpan.FromMinutes(5);

    private static WorkoutPlan TwoDrillPlan() => WorkoutPlanFixtures.Workout([WorkoutPlanFixtures.Round(
        "r1",
        20,
        0,
        WorkoutPlanFixtures.Drill("d1", DrillExecutionMode.IndividualCommands, 10),
        WorkoutPlanFixtures.Drill("d2", DrillExecutionMode.IndividualCommands, 10))]);

    [Test]
    public async Task PaceButtons_AreConfirmedOutLoud()
    {
        var rig = new ExecutionTestRig();
        var run = rig.Engine.Handle(new StartWorkoutCommand(TwoDrillPlan()));
        await rig.Pump(TimeSpan.FromSeconds(3));

        rig.Control.Handle(new AdjustPaceCommand(PaceDirection.Slower));
        await rig.Pump(TimeSpan.FromSeconds(2));
        rig.Control.Handle(new AdjustPaceCommand(PaceDirection.Faster));
        await rig.PumpUntilDone(run, Limit);

        Assert.That(rig.Plays("slowing-down").Count(), Is.EqualTo(1));
        Assert.That(rig.Plays("speeding-up").Count(), Is.EqualTo(1));
    }

    [TestCase(PaceDirection.Faster, "speeding-up")]
    [TestCase(PaceDirection.Slower, "slowing-down")]
    public async Task PaceButtons_ASeriesOfTapsIsAnnouncedOnce(PaceDirection direction, string line)
    {
        var rig = new ExecutionTestRig();
        var run = rig.Engine.Handle(new StartWorkoutCommand(TwoDrillPlan()));
        await rig.Pump(TimeSpan.FromSeconds(3));

        for (var i = 0; i < 4; i++)
        {
            rig.Control.Handle(new AdjustPaceCommand(direction));
            await rig.Pump(TimeSpan.FromSeconds(1));
        }

        await rig.PumpUntilDone(run, Limit);

        Assert.That(rig.Plays(line).Count(), Is.EqualTo(1));
    }

    [Test]
    public async Task PaceButtons_ATapAfterAQuietSpellIsAnnouncedAgain()
    {
        var rig = new ExecutionTestRig();
        var run = rig.Engine.Handle(new StartWorkoutCommand(TwoDrillPlan()));
        await rig.Pump(TimeSpan.FromSeconds(3));

        rig.Control.Handle(new AdjustPaceCommand(PaceDirection.Faster));
        await rig.Pump(TimeSpan.FromSeconds(5));
        rig.Control.Handle(new AdjustPaceCommand(PaceDirection.Faster));
        await rig.PumpUntilDone(run, Limit);

        Assert.That(rig.Plays("speeding-up").Count(), Is.EqualTo(2));
    }

    [Test]
    public async Task PaceButtons_ASecondSeriesIsAnnouncedWhileTheFirstConfirmationIsStillBeingSaid()
    {
        var rig = new ExecutionTestRig(new Dictionary<string, int> { ["speeding-up"] = 6000 });
        var run = rig.Engine.Handle(new StartWorkoutCommand(TwoDrillPlan()));
        await rig.Pump(TimeSpan.FromSeconds(3));

        rig.Control.Handle(new AdjustPaceCommand(PaceDirection.Faster));
        await rig.Pump(TimeSpan.FromSeconds(4));
        rig.Control.Handle(new AdjustPaceCommand(PaceDirection.Faster));
        await rig.PumpUntilDone(run, Limit);

        Assert.That(rig.Plays("speeding-up").Count(), Is.EqualTo(2));
    }

    [Test]
    public async Task PaceButtons_AConfirmationStillWaitingForTheVoiceCoversLaterTaps()
    {
        var rig = new ExecutionTestRig(new Dictionary<string, int> { ["cross"] = 8000 });
        var run = rig.Engine.Handle(new StartWorkoutCommand(TwoDrillPlan()));
        await rig.Pump(TimeSpan.FromSeconds(3));
        _ = rig.Audio.Handle(new EnqueueAudioCueCommand([new AudioFragmentKey(AudioFragmentCategory.Technique, "cross")], AudioCuePriority.High), CancellationToken.None);
        await rig.Pump(TimeSpan.FromSeconds(1));

        rig.Control.Handle(new AdjustPaceCommand(PaceDirection.Faster));
        await rig.Pump(TimeSpan.FromSeconds(4));
        rig.Control.Handle(new AdjustPaceCommand(PaceDirection.Faster));
        await rig.PumpUntilDone(run, Limit);

        Assert.That(rig.Plays("speeding-up").Count(), Is.EqualTo(1));
    }

    [Test]
    public async Task PaceButtons_AnEarlierConfirmationStartingDoesNotCountForTheOneStillWaiting()
    {
        var rig = new ExecutionTestRig(new Dictionary<string, int> { ["cross"] = 5000, ["speeding-up"] = 4000 });
        var run = rig.Engine.Handle(new StartWorkoutCommand(TwoDrillPlan()));
        await rig.Pump(TimeSpan.FromSeconds(3));
        _ = rig.Audio.Handle(new EnqueueAudioCueCommand([new AudioFragmentKey(AudioFragmentCategory.Technique, "cross")], AudioCuePriority.High), CancellationToken.None);
        await rig.Pump(TimeSpan.FromSeconds(1));
        rig.Control.Handle(new AdjustPaceCommand(PaceDirection.Faster));
        rig.Control.Handle(new AdjustPaceCommand(PaceDirection.Slower));
        // The voice is free again four seconds later, so by now the taps are further apart than one series.
        for (var i = 0; i < 100 && !rig.Plays("speeding-up").Any(); i++)
        {
            await rig.Pump(TimeSpan.FromMilliseconds(100));
        }

        Assert.That(rig.Plays("speeding-up").Count(), Is.EqualTo(1), "the first confirmation is being said");
        Assert.That(rig.Plays("slowing-down"), Is.Empty, "the second one still waits");

        rig.Control.Handle(new AdjustPaceCommand(PaceDirection.Slower));
        await rig.PumpUntilDone(run, Limit);

        Assert.That(rig.Plays("slowing-down").Count(), Is.EqualTo(1));
    }

    [Test]
    public async Task Skip_EndsTheRoundAtOnceAndTheRestBeforeTheNextOne()
    {
        var rig = new ExecutionTestRig();
        var run = rig.Engine.Handle(new StartWorkoutCommand(TwoRoundPlan()));
        await rig.Pump(TimeSpan.FromSeconds(5));

        Assert.That(rig.Control.Handle(new SkipSegmentCommand()), Is.True);
        await rig.Pump(TimeSpan.FromMilliseconds(500));
        Assert.That(rig.Engine.Snapshot!.State, Is.EqualTo(WorkoutExecutionState.Resting), "the rest of the skipped round still runs");

        Assert.That(rig.Control.Handle(new SkipSegmentCommand()), Is.True);
        await rig.Pump(TimeSpan.FromMilliseconds(500));
        Assert.That((rig.Engine.Snapshot!.State, rig.Engine.Snapshot.BlockIndex), Is.EqualTo((WorkoutExecutionState.Active, 1)));

        var summary = await rig.PumpUntilDone(run, Limit);
        Assert.That(summary.FinalState, Is.EqualTo(WorkoutExecutionState.Completed));
        Assert.That(summary.TrainingElapsed.TotalSeconds, Is.EqualTo(5 + 20).Within(1.5), "only the last round runs in full");
    }

    /// <summary>
    /// A slower pace makes the engine work out its next wait anew; the skip comes at each time it reads the clock while doing so, also after it has
    /// looked for a skip and before it starts to wait.
    /// </summary>
    [Test]
    public async Task ASkipWhileTheEngineDecidesHowLongToWait_EndsTheRoundAtOnce([Range(1, 9)] int clockRead)
    {
        var rig = new ExecutionTestRig();
        var plan = WorkoutPlanFixtures.Workout([
            WorkoutPlanFixtures.Round("r1", 60, 20, ReferenceTimings.TimedDrill("d", DrillExecutionMode.IndividualCommands, 60)),
            WorkoutPlanFixtures.Round("r2", 10, 0, ReferenceTimings.TimedDrill("e", DrillExecutionMode.IndividualCommands, 10)),
        ]);
        var run = rig.Engine.Handle(new StartWorkoutCommand(plan));
        while (!rig.Plays("jab").Any(play => play.End is not null))
        {
            await rig.Pump(TimeSpan.FromMilliseconds(100));
        }

        var reads = 0;
        var skipped = false;
        rig.Clock.TimeRead = () =>
        {
            if (Interlocked.Increment(ref reads) == clockRead)
            {
                skipped = rig.Control.Handle(new SkipSegmentCommand());
            }
        };
        rig.Control.Handle(new AdjustPaceCommand(PaceDirection.Slower));
        await rig.Pump(TimeSpan.FromMilliseconds(100));
        rig.Clock.TimeRead = null;

        Assert.That(skipped, Is.True);
        Assert.That(rig.Engine.Snapshot!.State, Is.EqualTo(WorkoutExecutionState.Resting));
        await rig.PumpUntilDone(run, Limit);
    }

    [Test]
    public async Task Skip_IsIgnoredWithNothingRunning()
    {
        var rig = new ExecutionTestRig();
        Assert.That(rig.Control.Handle(new SkipSegmentCommand()), Is.False, "nothing running");
        var run = rig.Engine.Handle(new StartWorkoutCommand(TwoDrillPlan()));
        await rig.Pump(TimeSpan.FromMilliseconds(200));
        Assert.That(rig.Control.Handle(new SkipSegmentCommand()), Is.False, "still preparing");

        await rig.Pump(TimeSpan.FromSeconds(3));
        rig.Control.Handle(new PauseWorkoutCommand());
        Assert.That(rig.Control.Handle(new SkipSegmentCommand()), Is.False, "paused");
        rig.Control.Handle(new ResumeWorkoutCommand());
        await rig.PumpUntilDone(run, Limit);
    }

    private static WorkoutPlan TwoRoundPlan() => WorkoutPlanFixtures.Workout([
        WorkoutPlanFixtures.Round("r1", 20, 30, WorkoutPlanFixtures.Drill("d1", DrillExecutionMode.Conditioning, 10)),
        WorkoutPlanFixtures.Round("r2", 20, 0, WorkoutPlanFixtures.Drill("d2", DrillExecutionMode.Conditioning, 10)),
    ]);

    [Test]
    public async Task AudioSession_IsHeldForTheWholeRunAndReleased()
    {
        var rig = new ExecutionTestRig();
        var run = rig.Engine.Handle(new StartWorkoutCommand(TwoDrillPlan()));
        await rig.Pump(TimeSpan.FromSeconds(3));
        Assert.That((rig.AudioSession.Begins, rig.AudioSession.Ends), Is.EqualTo((1, 0)));

        await rig.PumpUntilDone(run, Limit);
        Assert.That((rig.AudioSession.Begins, rig.AudioSession.Ends), Is.EqualTo((1, 1)));
    }

    [Test]
    public async Task AudioSession_RefusedByThePlatform_DoesNotStopTheWorkout()
    {
        var rig = new ExecutionTestRig();
        rig.AudioSession.FailBegin = true;
        var summary = await rig.PumpUntilDone(rig.Engine.Handle(new StartWorkoutCommand(TwoDrillPlan())), Limit);
        Assert.That(summary.FinalState, Is.EqualTo(WorkoutExecutionState.Completed));
        Assert.That(rig.AudioSession.Ends, Is.EqualTo(1));
    }
}
