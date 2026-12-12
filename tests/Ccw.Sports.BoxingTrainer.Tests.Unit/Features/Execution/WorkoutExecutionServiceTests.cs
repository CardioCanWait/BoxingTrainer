using Ccw.Sports.BoxingTrainer.Application.Features.Execution.Commands;
using Ccw.Sports.BoxingTrainer.Domain.Execution;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Workouts;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Execution;

/// <summary>Engine core: block sequencing, command spacing, rest, pause and resume, countdown synchronisation and cancellation, on a virtual clock.</summary>
[TestFixture]
public sealed class WorkoutExecutionServiceTests
{
    private static readonly TimeSpan Limit = TimeSpan.FromMinutes(5);

    private static WorkoutPlan Plan(params RoundPlan[] rounds) => WorkoutPlanFixtures.Workout(rounds);

    private static RoundPlan SimpleRound(string id, int seconds, int rest = 0, DrillExecutionMode mode = DrillExecutionMode.IndividualCommands) =>
        WorkoutPlanFixtures.Round(id, seconds, rest, ReferenceTimings.TimedDrill(id + "-d", mode, seconds));

    [Test]
    public async Task SingleRound_RunsToCompletionAndCallsTechniquesAtTheCommandInterval()
    {
        var rig = new ExecutionTestRig();
        var run = rig.Engine.Handle(new StartWorkoutCommand(Plan(SimpleRound("r1", 10))));
        var summary = await rig.PumpUntilDone(run, Limit);

        Assert.Multiple(() =>
        {
            Assert.That(summary.FinalState, Is.EqualTo(WorkoutExecutionState.Completed));
            Assert.That(summary.TrainingElapsed, Is.EqualTo(TimeSpan.FromSeconds(10)).Within(100).Milliseconds);
            Assert.That(rig.Player.OverlapDetected, Is.False);
            var calls = rig.Player.Plays.Where(p => p.Key.Category == Ccw.Sports.BoxingTrainer.Domain.Audio.AudioFragmentCategory.Technique).ToList();
            Assert.That(calls.Select(c => c.Key.Name).Take(4), Is.EqualTo(new[] { "jab", "cross", "jab", "cross" }));
            Assert.That(calls.Count, Is.EqualTo(5));
            Assert.That((calls[1].Start - calls[0].Start).TotalSeconds, Is.EqualTo(2).Within(0.2));
            Assert.That(rig.Player.Plays.First().Key.ToString(), Is.EqualTo("transition.get-ready"));
            Assert.That(rig.Player.Plays.Last().Key.ToString(), Is.EqualTo("transition.workout-complete"));
        });
    }

    [Test]
    public async Task StatesProgressThroughPreparingActiveRestingAndCompleted()
    {
        var rig = new ExecutionTestRig();
        var run = rig.Engine.Handle(new StartWorkoutCommand(Plan(SimpleRound("r1", 6, 4), SimpleRound("r2", 6))));
        var summary = await rig.PumpUntilDone(run, Limit);

        var states = new List<WorkoutExecutionState>();
        foreach (var state in rig.Snapshots.Select(s => s.State).Where(st => states.Count == 0 || states[^1] != st))
        {
            states.Add(state);
        }

        Assert.Multiple(() =>
        {
            Assert.That(states, Is.EqualTo(new[] { WorkoutExecutionState.Preparing, WorkoutExecutionState.Active, WorkoutExecutionState.Resting, WorkoutExecutionState.Active, WorkoutExecutionState.Completed }));
            Assert.That(summary.TrainingElapsed, Is.EqualTo(TimeSpan.FromSeconds(16)).Within(150).Milliseconds);
            Assert.That(rig.Snapshots.Where(s => s.State == WorkoutExecutionState.Resting).All(s => s.BlockIndex == 0), Is.True);
            Assert.That(rig.Snapshots.Any(s => s.BlockIndex == 1 && s.BlockKind == Ccw.Sports.BoxingTrainer.Primitives.Features.Execution.WorkoutBlockKind.Round), Is.True);
            Assert.That(rig.Plays("rest-start").Count(), Is.EqualTo(1));
            Assert.That(rig.Plays("round-start").Count(), Is.EqualTo(1));
            Assert.That(rig.Plays("last-round").Count(), Is.EqualTo(1));
            Assert.That(rig.Plays("round-end").Count(), Is.EqualTo(1));
            Assert.That(rig.Engine.Snapshot!.State, Is.EqualTo(WorkoutExecutionState.Completed));
        });
    }

    [Test]
    public async Task PauseStopsTheTrainingClockAndSilencesSpeech_ResumeContinuesWithTheRemainingRoundTime()
    {
        var rig = new ExecutionTestRig();
        var run = rig.Engine.Handle(new StartWorkoutCommand(Plan(SimpleRound("r1", 10))));
        await rig.Pump(TimeSpan.FromSeconds(4));
        var elapsedBefore = rig.Engine.Snapshot!.TrainingElapsed;

        Assert.That(rig.Control.Handle(new PauseWorkoutCommand()), Is.True);
        var playsAtPause = rig.Player.Plays.Count;
        await rig.Pump(TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(1));
        var paused = rig.Engine.Snapshot!;

        Assert.Multiple(() =>
        {
            Assert.That(paused.State, Is.EqualTo(WorkoutExecutionState.Paused));
            Assert.That(paused.PausedFrom, Is.EqualTo(WorkoutExecutionState.Active));
            Assert.That(paused.TrainingElapsed, Is.EqualTo(elapsedBefore).Within(100).Milliseconds);
            Assert.That(rig.Player.Plays.Count, Is.EqualTo(playsAtPause));
            Assert.That(rig.Control.Handle(new PauseWorkoutCommand()), Is.False);
        });

        Assert.That(rig.Control.Handle(new ResumeWorkoutCommand()), Is.True);
        var summary = await rig.PumpUntilDone(run, Limit);
        Assert.Multiple(() =>
        {
            Assert.That(summary.FinalState, Is.EqualTo(WorkoutExecutionState.Completed));
            Assert.That(summary.TrainingElapsed, Is.EqualTo(TimeSpan.FromSeconds(10)).Within(150).Milliseconds);
            Assert.That(rig.Control.Handle(new ResumeWorkoutCommand()), Is.False);
        });
    }

    [Test]
    public async Task PauseDuringRest_ResumesBackIntoRest()
    {
        var rig = new ExecutionTestRig();
        var run = rig.Engine.Handle(new StartWorkoutCommand(Plan(SimpleRound("r1", 4, 10), SimpleRound("r2", 4))));
        await rig.Pump(TimeSpan.FromSeconds(7));
        Assert.That(rig.Engine.Snapshot!.State, Is.EqualTo(WorkoutExecutionState.Resting));

        Assert.That(rig.Control.Handle(new PauseWorkoutCommand()), Is.True);
        await rig.Pump(TimeSpan.FromSeconds(60), TimeSpan.FromSeconds(1));
        Assert.That(rig.Engine.Snapshot!.PausedFrom, Is.EqualTo(WorkoutExecutionState.Resting));
        Assert.That(rig.Control.Handle(new ResumeWorkoutCommand()), Is.True);
        Assert.That(rig.Engine.Snapshot!.State, Is.EqualTo(WorkoutExecutionState.Resting));

        var summary = await rig.PumpUntilDone(run, Limit);
        Assert.That(summary.TrainingElapsed, Is.EqualTo(TimeSpan.FromSeconds(18)).Within(200).Milliseconds);
    }

    [Test]
    public async Task PauseWhileGetReadyIsSpeaking_RepeatsTheCueAfterResume()
    {
        var rig = new ExecutionTestRig();
        var run = rig.Engine.Handle(new StartWorkoutCommand(Plan(SimpleRound("r1", 4))));
        await rig.Pump(TimeSpan.FromMilliseconds(100));
        Assert.That(rig.Control.Handle(new PauseWorkoutCommand()), Is.True);
        await rig.Pump(TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(1));
        Assert.That(rig.Engine.Snapshot!.PausedFrom, Is.EqualTo(WorkoutExecutionState.Preparing));
        Assert.That(rig.Control.Handle(new ResumeWorkoutCommand()), Is.True);
        var summary = await rig.PumpUntilDone(run, Limit);

        Assert.That(summary.FinalState, Is.EqualTo(WorkoutExecutionState.Completed));
        Assert.That(rig.Plays("get-ready").Count(), Is.EqualTo(2));
    }

    [Test]
    public async Task ExerciseCountdownStartsOnlyAfterTheInstructionAudioHasFinished()
    {
        var rig = new ExecutionTestRig();
        var conditioning = ReferenceTimings.TimedDrill("d1", DrillExecutionMode.Conditioning, 30);
        var follow = ReferenceTimings.TimedDrill("d2", DrillExecutionMode.IndividualCommands, 30);
        var plan = Plan(WorkoutPlanFixtures.Round("r1", 90, 0, conditioning, follow));
        var run = rig.Engine.Handle(new StartWorkoutCommand(plan));
        await rig.PumpUntilDone(run, Limit);

        var announcementEnd = rig.Plays("thirty-seconds-start").Single().End!.Value;
        var firstDrill2Call = rig.Plays("jab").First(p => p.Start > announcementEnd).Start;
        Assert.Multiple(() =>
        {
            // Announcement is jab, cross, "30 seconds" (3 x 400 ms); the 30 s countdown must begin after it, not at its start.
            Assert.That(firstDrill2Call - announcementEnd, Is.EqualTo(TimeSpan.FromSeconds(30)).Within(TimeSpan.FromMilliseconds(300)));
            Assert.That(rig.Plays("cross").Count(), Is.GreaterThanOrEqualTo(1));
        });
    }

    [Test]
    public async Task RoundEndStaysFixedEvenWhenTheAnnouncementEatsIntoTheLastDrill()
    {
        var rig = new ExecutionTestRig();
        var plan = Plan(WorkoutPlanFixtures.Round("r1", 20, 0, ReferenceTimings.TimedDrill("d1", DrillExecutionMode.Conditioning, 20)));
        var summary = await rig.PumpUntilDone(rig.Engine.Handle(new StartWorkoutCommand(plan)), Limit);
        Assert.That(summary.TrainingElapsed, Is.EqualTo(TimeSpan.FromSeconds(20)).Within(100).Milliseconds);
    }

    [Test]
    public async Task SelfPacedDrill_AnnouncesOnceThenStaysSilent()
    {
        var rig = new ExecutionTestRig();
        var plan = Plan(WorkoutPlanFixtures.Round("r1", 30, 0, ReferenceTimings.TimedDrill("d1", DrillExecutionMode.TimedSelfPacedRepetition, 30)));
        await rig.PumpUntilDone(rig.Engine.Handle(new StartWorkoutCommand(plan)), Limit);
        Assert.That(rig.Plays("jab").Count(), Is.EqualTo(1));
        Assert.That(rig.Plays("cross").Count(), Is.EqualTo(1));
    }

    [Test]
    public async Task CoachPacedRepetition_SpeaksTheWholeCombinationAtTheRepeatInterval()
    {
        var rig = new ExecutionTestRig();
        var plan = Plan(WorkoutPlanFixtures.Round("r1", 20, 0, ReferenceTimings.TimedDrill("d1", DrillExecutionMode.CoachPacedRepetition, 20)));
        await rig.PumpUntilDone(rig.Engine.Handle(new StartWorkoutCommand(plan)), Limit);
        var jabs = rig.Plays("jab").ToList();
        var crosses = rig.Plays("cross").ToList();
        Assert.That(jabs.Count, Is.EqualTo(6));
        Assert.That((jabs[1].Start - crosses[0].End!.Value).TotalSeconds, Is.EqualTo(3).Within(0.2), "the planned six seconds are cut to three of silence");
        Assert.That(crosses, Has.Count.EqualTo(6));
    }

    [Test]
    public async Task SecondStartIsRefusedWhileRunning_AndAllowedAfterwards()
    {
        var rig = new ExecutionTestRig();
        var first = rig.Engine.Handle(new StartWorkoutCommand(Plan(SimpleRound("r1", 4))));
        Assert.Throws<InvalidOperationException>(() => rig.Engine.Handle(new StartWorkoutCommand(Plan(SimpleRound("r2", 4)))));
        await rig.PumpUntilDone(first, Limit);

        var second = rig.Engine.Handle(new StartWorkoutCommand(Plan(SimpleRound("r3", 4))));
        Assert.That((await rig.PumpUntilDone(second, Limit)).FinalState, Is.EqualTo(WorkoutExecutionState.Completed));
    }

    [Test]
    public async Task CancellationInterruptsTheWorkout()
    {
        var rig = new ExecutionTestRig();
        using var cts = new CancellationTokenSource();
        var run = rig.Engine.Handle(new StartWorkoutCommand(Plan(SimpleRound("r1", 20))), cts.Token);
        await rig.Pump(TimeSpan.FromSeconds(3));
        await cts.CancelAsync();
        var summary = await rig.PumpUntilDone(run, TimeSpan.FromSeconds(5));

        Assert.That(summary.FinalState, Is.EqualTo(WorkoutExecutionState.Interrupted));
        Assert.That(summary.TrainingElapsed, Is.LessThan(TimeSpan.FromSeconds(6)));
        Assert.That(rig.Engine.Snapshot!.State, Is.EqualTo(WorkoutExecutionState.Interrupted));
    }

    [Test]
    public async Task RemovingAppTaskInterruptsTheWorkoutAndKeepsItsCheckpoint()
    {
        var rig = new ExecutionTestRig();
        var run = rig.Engine.Handle(new StartWorkoutCommand(Plan(SimpleRound("r1", 20))));
        await rig.Pump(TimeSpan.FromSeconds(3));
        var playsAtRemoval = rig.Player.Plays.Count;

        var removal = rig.TaskLifecycle.RemoveTaskAsync();
        var summary = await rig.PumpUntilDone(run, Limit);
        await removal;
        await rig.Pump(TimeSpan.FromSeconds(5));
        var history = await rig.History.ListAsync();

        Assert.Multiple(() =>
        {
            Assert.That(summary.FinalState, Is.EqualTo(WorkoutExecutionState.Interrupted));
            Assert.That(rig.Checkpoints.Stored, Is.Not.Null);
            Assert.That(history, Has.Count.EqualTo(1));
            Assert.That(history.Single().Plan, Is.EqualTo(Plan(SimpleRound("r1", 20))));
            Assert.That(rig.Player.Plays.Count, Is.EqualTo(playsAtRemoval));
            Assert.That(rig.AudioSession.Ends, Is.EqualTo(1));
            Assert.That(rig.TaskLifecycle.SubscriberCount, Is.Zero);
        });
    }

    [Test]
    public async Task RemovingAppTaskDuringAnAudioCueDoesNotAdvanceTheWorkout()
    {
        var rig = new ExecutionTestRig();
        var run = rig.Engine.Handle(new StartWorkoutCommand(Plan(SimpleRound("r1", 20))));
        await rig.PumpUntilCue("get-ready", run, TimeSpan.FromSeconds(5));
        Assert.That(rig.Player.ActivePlays, Is.GreaterThan(0));
        var playsAtRemoval = rig.Player.Plays.Count;

        var removal = rig.TaskLifecycle.RemoveTaskAsync();
        var summary = await rig.PumpUntilDone(run, Limit);
        await removal;
        await rig.Pump(TimeSpan.FromSeconds(5));

        Assert.Multiple(() =>
        {
            Assert.That(summary.FinalState, Is.EqualTo(WorkoutExecutionState.Interrupted));
            Assert.That(rig.Engine.Snapshot!.State, Is.EqualTo(WorkoutExecutionState.Interrupted));
            Assert.That(rig.Player.Plays.Count, Is.EqualTo(playsAtRemoval));
            Assert.That(rig.Player.Plays.Last().Cancelled, Is.True);
            Assert.That(rig.AudioSession.Ends, Is.EqualTo(1));
            Assert.That(rig.TaskLifecycle.SubscriberCount, Is.Zero);
        });
    }

    [Test]
    public async Task RemovingAppTaskWaitsForCheckpointWriteBeforeCompletingTheLifecycleSignal()
    {
        var rig = new ExecutionTestRig();
        var run = rig.Engine.Handle(new StartWorkoutCommand(Plan(SimpleRound("r1", 20), SimpleRound("r2", 20))));
        await rig.PumpUntilCue("round-start", run, TimeSpan.FromSeconds(5));
        var saveStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseSave = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        rig.Checkpoints.SaveDelay = async () =>
        {
            saveStarted.TrySetResult();
            await releaseSave.Task;
        };

        var removal = rig.TaskLifecycle.RemoveTaskAsync();
        await saveStarted.Task.WaitAsync(TimeSpan.FromSeconds(5));
        var elapsedWhileSaving = rig.Engine.Snapshot!.TrainingElapsed;

        Assert.Multiple(() =>
        {
            Assert.That(removal.IsCompleted, Is.False);
            Assert.That(rig.Player.Plays.Last().Cancelled, Is.True);
            Assert.That(rig.AudioSession.Ends, Is.Zero);
        });

        await rig.Pump(TimeSpan.FromSeconds(2));
        Assert.That(rig.Engine.Snapshot!.TrainingElapsed, Is.EqualTo(elapsedWhileSaving));
        Assert.That(removal.IsCompleted, Is.False);

        releaseSave.TrySetResult();
        await rig.PumpUntilDone(run, Limit);
        await removal;

        Assert.Multiple(() =>
        {
            Assert.That(rig.TaskLifecycle.SubscriberCount, Is.Zero);
            Assert.That(rig.AudioSession.Ends, Is.EqualTo(1));
        });
    }

    [Test]
    public async Task RemovingAppTaskKeepsTheCheckpointTimeFrozenAndRecoveryPaused()
    {
        var rig = new ExecutionTestRig();
        var plan = Plan(SimpleRound("r1", 20));
        await rig.TaskLifecycle.RemoveTaskAsync();
        var run = rig.Engine.Handle(new StartWorkoutCommand(plan));
        await rig.Pump(TimeSpan.FromSeconds(3));

        var removal = rig.TaskLifecycle.RemoveTaskAsync();
        var interrupted = await rig.PumpUntilDone(run, Limit);
        await removal;
        var checkpoint = rig.Checkpoints.Stored;
        Assert.That(checkpoint, Is.Not.Null);

        await rig.Pump(TimeSpan.FromSeconds(20));
        var playsBeforeRecovery = rig.Player.Plays.Count;
        var recovered = rig.Engine.Handle(new StartWorkoutCommand(plan, checkpoint));
        await rig.Pump(TimeSpan.FromSeconds(2));

        Assert.Multiple(() =>
        {
            Assert.That(rig.Engine.Snapshot!.State, Is.EqualTo(WorkoutExecutionState.Paused));
            Assert.That(rig.Engine.Snapshot.TrainingElapsed, Is.EqualTo(interrupted.TrainingElapsed));
            Assert.That(rig.Player.Plays.Count, Is.EqualTo(playsBeforeRecovery), "Recovery does not play audio before an explicit resume.");
            Assert.That(rig.TaskLifecycle.SubscriberCount, Is.EqualTo(1));
        });

        var recoveryRemoval = rig.TaskLifecycle.RemoveTaskAsync();
        var recoveredInterruption = await rig.PumpUntilDone(recovered, Limit);
        await recoveryRemoval;
        var savedAfterRecoveryRemoval = rig.Checkpoints.Stored;

        Assert.Multiple(() =>
        {
            Assert.That(recoveredInterruption.FinalState, Is.EqualTo(WorkoutExecutionState.Interrupted));
            Assert.That(rig.TaskLifecycle.SubscriberCount, Is.Zero);
            Assert.That(rig.AudioSession.Ends, Is.EqualTo(2));
            Assert.That(savedAfterRecoveryRemoval, Is.Not.Null);
            Assert.That(savedAfterRecoveryRemoval!.TrainingElapsed, Is.EqualTo(recoveredInterruption.TrainingElapsed));
        });
    }

    [Test]
    public void CommandsWithoutARunAreIgnoredAndNullsAreRejected()
    {
        var rig = new ExecutionTestRig();
        Assert.That(rig.Engine.Snapshot, Is.Null);
        Assert.That(rig.Control.Handle(new PauseWorkoutCommand()), Is.False);
        Assert.That(rig.Control.Handle(new ResumeWorkoutCommand()), Is.False);
        Assert.Throws<ArgumentNullException>(() => rig.Engine.Handle((StartWorkoutCommand)null!));
        Assert.Throws<ArgumentNullException>(() => rig.Engine.Handle(new StartWorkoutCommand(null!)));
    }

    [Test]
    public async Task StartIsRefusedUntilTheClosingAnnouncementHasFinished()
    {
        var rig = new ExecutionTestRig();
        var first = rig.Engine.Handle(new StartWorkoutCommand(Plan(SimpleRound("r1", 4))));
        for (var i = 0; i < 400 && rig.Engine.Snapshot!.State != WorkoutExecutionState.Completed; i++)
        {
            await rig.Pump(TimeSpan.FromMilliseconds(100));
        }

        // Completed is reported while "workout complete" is still being spoken (400 ms): the run is not over yet.
        Assert.That(rig.Engine.Snapshot!.State, Is.EqualTo(WorkoutExecutionState.Completed));
        Assert.That(first.IsCompleted, Is.False);
        Assert.Throws<InvalidOperationException>(() => rig.Engine.Handle(new StartWorkoutCommand(Plan(SimpleRound("r2", 4)))));
        await rig.PumpUntilDone(first, Limit);
        Assert.DoesNotThrow(() => rig.Engine.Handle(new StartWorkoutCommand(Plan(SimpleRound("r3", 4)))));
    }

    [Test]
    public async Task PauseRacingWithTheCueQueue_NeverLetsSpeechStartWhilePaused()
    {
        var rig = new ExecutionTestRig();
        var run = rig.Engine.Handle(new StartWorkoutCommand(Plan(SimpleRound("r1", 30))));
        // Pause and resume at many different instants, including mid-cue and right at command boundaries.
        for (var i = 0; i < 40; i++)
        {
            await rig.Pump(TimeSpan.FromMilliseconds(130));
            Assert.That(rig.Control.Handle(new PauseWorkoutCommand()), Is.True);
            var plays = rig.Player.Plays.Count;
            await rig.Pump(TimeSpan.FromMilliseconds(1000), TimeSpan.FromMilliseconds(250));
            Assert.That(rig.Player.Plays.Count, Is.EqualTo(plays), $"speech started while paused (iteration {i})");
            Assert.That(rig.Control.Handle(new ResumeWorkoutCommand()), Is.True);
        }

        var summary = await rig.PumpUntilDone(run, Limit);
        Assert.That(summary.FinalState, Is.EqualTo(WorkoutExecutionState.Completed));
        Assert.That(rig.Player.OverlapDetected, Is.False);
    }

    [Test]
    public async Task UnspeakableAnnouncement_DoesNotStopTheWorkoutAndTheCountdownStartsWithoutIt()
    {
        var rig = new ExecutionTestRig("cross");
        var plan = Plan(WorkoutPlanFixtures.Round("r1", 30, 0, ReferenceTimings.TimedDrill("d1", DrillExecutionMode.Conditioning, 30)));
        var summary = await rig.PumpUntilDone(rig.Engine.Handle(new StartWorkoutCommand(plan)), Limit);

        Assert.That(summary.FinalState, Is.EqualTo(WorkoutExecutionState.Completed));
        Assert.That(rig.Plays("thirty-seconds-start").Count(), Is.EqualTo(0));
        Assert.That(summary.TrainingElapsed, Is.EqualTo(TimeSpan.FromSeconds(30)).Within(150).Milliseconds);
    }
}
