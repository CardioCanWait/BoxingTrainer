using Ccw.Sports.BoxingTrainer.Application.Features.Execution.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services;
using Ccw.Sports.BoxingTrainer.Domain.Audio;
using Ccw.Sports.BoxingTrainer.Domain.Execution;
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
    private const string ManualOnlyCategory = "ManualOnly";
    private static readonly TimeSpan Limit = TimeSpan.FromMinutes(10);
    private static readonly string[] Parts = [.. PureWarmUpExplanation.Parts().Select(k => k.Name)];

    private static DrillPlan Exercise(string id) =>
        new(id, WorkoutObjective.Technique, DrillExecutionMode.Conditioning, [new TechniqueCall("jumping-jacks", TechniqueCategory.WarmUp)],
            TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(30));

    private static WorkoutPlan Plan(int exercises = 3, DrillPlan? roundDrill = null) =>
        WorkoutPlanFixtures.Workout(
            [WorkoutPlanFixtures.Round("r1", 30, 0, roundDrill ?? WorkoutPlanFixtures.CalledDrill("r1-d"))],
            warmUp: WorkoutPlanFixtures.Round("w", exercises * 30, 0, [.. Enumerable.Range(1, exercises).Select(i => Exercise($"w-d{i}"))]));

    private static async Task<ExecutionTestRig> RunAsync(ExecutionTestRig rig, WorkoutPlan plan)
    {
        await rig.PumpUntilDone(rig.Engine.Handle(new StartWorkoutCommand(plan)), Limit);
        return rig;
    }

    private static string[] Told(ExecutionTestRig rig) => [.. rig.Player.Plays.Select(p => p.Key.Name).Where(n => n.StartsWith("explain-", StringComparison.Ordinal))];

    private static bool IsRoundOpening(string name) =>
        name is "round-start" or "round-middle-go" or "round-middle-next" or "last-round" || name.StartsWith("round-number-", StringComparison.Ordinal);

    private static string[] TimeCallsInTheWarmUp(ExecutionTestRig rig) =>
    [
        .. rig.Player.Plays.Where(p => p.Start < rig.Player.Plays.First(opening => IsRoundOpening(opening.Key.Name)).Start && p.Key.Name is "twenty-seconds-left" or "ten-seconds-left")
            .Select(p => p.Key.Name),
    ];

    private static double Seconds(ExecutionTestRig rig, string name, int occurrence = 0) => rig.Plays(name).ElementAt(occurrence).Start.TotalSeconds;

    [Category(ManualOnlyCategory)]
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
            Assert.That(Seconds(rig, "almost-there") - Seconds(rig, "jumping-jacks"), Is.EqualTo(25).Within(0.5), "five seconds before the exercise time ends");
            Assert.That(TimeCallsInTheWarmUp(rig), Is.Empty);
            Assert.That(rig.Player.Plays.Any(play => play.Key.Name is "breathe" or "good" or "keep-going" or "stay-sharp"), Is.False);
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
    public async Task TheExplanationAndAlmostThere_AreSaidInTheNormalTone()
    {
        var rig = await RunAsync(ExecutionTestRig.WithWarmUpExplanation(everyTone: true), Plan(1));

        var tones = rig.Player.Plays.Where(p => p.Key.Name == "almost-there" || p.Key.Name.StartsWith("explain-", StringComparison.Ordinal)).Select(p => p.Key.Tone);

        Assert.That(tones, Is.Not.Empty.And.All.EqualTo(VoiceTone.Normal));
    }

    [Test]
    public void TheSetting_IsOnUntilSwitchedOff() =>
        Assert.That(new WarmUpExplanationService(new InMemorySettings()).Handle(new GetWarmUpExplanationQuery()), Is.True);

    [Test]
    public async Task AWorkoutWithoutCalledCombinations_IsNotExplained()
    {
        var rig = await RunAsync(ExecutionTestRig.WithWarmUpExplanation(), Plan(1, WorkoutPlanFixtures.Drill("r1-d", seconds: 20)));

        Assert.Multiple(() =>
        {
            Assert.That(Told(rig), Is.Empty);
            Assert.That(rig.Player.Plays.Any(play => play.Key.Name is "breathe" or "good" or "keep-going" or "stay-sharp"), Is.True);
        });
    }

    [Category(ManualOnlyCategory)]
    [Test]
    public async Task EmptyLegacyCalledDrillDoesNotEnableExplanationButPlayableCallStillDoes()
    {
        var emptyLegacyCall = new DrillPlan("legacy-empty-call", WorkoutObjective.Technique, DrillExecutionMode.CalledCombination,
            [new TechniqueCall("switch-stance", TechniqueCategory.Footwork)], TimeSpan.FromSeconds(10), TimeSpan.FromMilliseconds(460),
            performTime: TimeSpan.FromSeconds(3));
        var warmUp = WorkoutPlanFixtures.Round("w", 30, 0, [Exercise("w-d1")]);
        var emptyOnlyPlan = WorkoutPlanFixtures.Workout(
            [WorkoutPlanFixtures.Round("r1", 30, 0, emptyLegacyCall)], warmUp: warmUp);
        var mixedPlan = WorkoutPlanFixtures.Workout(
            [WorkoutPlanFixtures.Round("r1", 30, 0, emptyLegacyCall, WorkoutPlanFixtures.CalledDrill("playable-call"))], warmUp: warmUp);

        var emptyOnlyRig = await RunAsync(ExecutionTestRig.WithWarmUpExplanation(), emptyOnlyPlan);
        var mixedRig = await RunAsync(ExecutionTestRig.WithWarmUpExplanation(), mixedPlan);

        Assert.Multiple(() =>
        {
            Assert.That(Told(emptyOnlyRig), Is.Empty, "empty legacy called cues do not enable the explanation");
            Assert.That(Told(mixedRig), Is.Not.Empty, "a playable combination still enables the explanation");
        });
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

    /// <summary>With the longest recorded take of every part and a long exercise name, the six exercises of a three minute warm-up still carry the whole talk.</summary>
    [Category(ManualOnlyCategory)]
    [Test]
    public async Task AThreeMinuteWarmUp_TellsTheWholeExplanation()
    {
        int[] longestTakes = [4508, 9156, 7563, 4679, 15044, 4648, 4861, 8012, 7433, 6998];
        var lengths = Parts.Zip(longestTakes).ToDictionary(p => p.First, p => p.Second);
        lengths["jumping-jacks"] = 2200;
        lengths["thirty-seconds-start"] = 2000;

        var rig = await RunAsync(ExecutionTestRig.WithWarmUpExplanation(lengths), Plan(6));

        Assert.That(Told(rig), Is.EqualTo(Parts));
    }

    [Test]
    public async Task APartCutOffByAPause_IsSaidAgain()
    {
        var rig = ExecutionTestRig.WithWarmUpExplanation(new Dictionary<string, int> { [Parts[0]] = 4000 });
        var run = rig.Engine.Handle(new StartWorkoutCommand(Plan(1)));
        await rig.PumpUntilCue(Parts[0], run, TimeSpan.FromSeconds(10));

        rig.Control.Handle(new PauseWorkoutCommand());
        await rig.Pump(TimeSpan.FromSeconds(5));
        rig.Control.Handle(new ResumeWorkoutCommand());
        await rig.PumpUntilDone(run, Limit);

        Assert.That(Told(rig), Is.EqualTo(new[] { Parts[0], Parts[0], Parts[1] }));
    }

    [Category(ManualOnlyCategory)]
    [Test]
    public async Task DisablingDuringAnExplanation_CancelsTheCurrentPartAndSuppressesRemainingParts()
    {
        var explanation = new WarmUpExplanationService(new InMemorySettings());
        var rig = ExecutionTestRig.WithWarmUpExplanation(new Dictionary<string, int> { [Parts[0]] = 4000 }, explanation: explanation);
        var run = rig.Engine.Handle(new StartWorkoutCommand(Plan(2)));
        await rig.PumpUntilCue(Parts[0], run, TimeSpan.FromSeconds(10));

        explanation.Handle(new SaveWarmUpExplanationCommand(false));
        rig.SettingsRefresh.Handle(new RefreshWorkoutSettingsCommand());
        await rig.PumpUntilDone(run, Limit);

        Assert.Multiple(() =>
        {
            Assert.That(rig.Plays(Parts[0]).Single().Cancelled, Is.True);
            Assert.That(Told(rig), Is.EqualTo(new[] { Parts[0] }));
            Assert.That(TimeCallsInTheWarmUp(rig), Is.Not.Empty);
        });
    }

    [Category(ManualOnlyCategory)]
    [Test]
    public async Task DisablingDuringSettingsPause_DoesNotReplayAnInterruptedPartAfterResume()
    {
        var explanation = new WarmUpExplanationService(new InMemorySettings());
        var rig = ExecutionTestRig.WithWarmUpExplanation(new Dictionary<string, int> { [Parts[0]] = 4000 }, explanation: explanation);
        var run = rig.Engine.Handle(new StartWorkoutCommand(Plan(2)));
        await rig.PumpUntilCue(Parts[0], run, TimeSpan.FromSeconds(10));

        rig.Control.Handle(new PauseWorkoutCommand());
        explanation.Handle(new SaveWarmUpExplanationCommand(false));
        rig.SettingsRefresh.Handle(new RefreshWorkoutSettingsCommand());
        rig.Control.Handle(new ResumeWorkoutCommand());
        await rig.PumpUntilDone(run, Limit);

        Assert.That(rig.Plays(Parts[0]).Single().Cancelled, Is.True);
        Assert.That(Told(rig), Is.EqualTo(new[] { Parts[0] }));
    }

    [Test]
    public async Task DisablingAndImmediatelyReEnablingDuringSettingsPause_DoesNotInterruptTheWorkout()
    {
        var explanation = new WarmUpExplanationService(new InMemorySettings());
        var rig = ExecutionTestRig.WithWarmUpExplanation(new Dictionary<string, int> { [Parts[0]] = 4000 }, explanation: explanation);
        var run = rig.Engine.Handle(new StartWorkoutCommand(Plan(2)));
        await rig.PumpUntilCue(Parts[0], run, TimeSpan.FromSeconds(10));

        Assert.That(rig.Control.Handle(new PauseWorkoutCommand()), Is.True);
        explanation.Handle(new SaveWarmUpExplanationCommand(false));
        rig.SettingsRefresh.Handle(new RefreshWorkoutSettingsCommand());
        explanation.Handle(new SaveWarmUpExplanationCommand(true));
        rig.SettingsRefresh.Handle(new RefreshWorkoutSettingsCommand());
        rig.Control.Handle(new ResumeWorkoutCommand());

        await rig.PumpUntilDone(run, Limit);

        Assert.Multiple(() =>
        {
            Assert.That(rig.Engine.Snapshot?.State, Is.EqualTo(WorkoutExecutionState.Completed));
            Assert.That(Told(rig), Is.Not.Empty);
            Assert.That(rig.Player.OverlapDetected, Is.False);
        });
    }

    [Category(ManualOnlyCategory)]
    [Test]
    public async Task DisablingAndReEnabling_ResumesFromTheNextUntoldPart()
    {
        var explanation = new WarmUpExplanationService(new InMemorySettings());
        var rig = ExecutionTestRig.WithWarmUpExplanation(explanation: explanation);
        var run = rig.Engine.Handle(new StartWorkoutCommand(Plan(3)));
        await rig.PumpUntilCue(Parts[0], run, TimeSpan.FromSeconds(10));
        while (rig.Plays(Parts[0]).First().End is null)
        {
            await rig.Pump(TimeSpan.FromMilliseconds(50));
        }

        await ExecutionTestRig.Settle();
        await rig.Pump(TimeSpan.FromMilliseconds(100));
        explanation.Handle(new SaveWarmUpExplanationCommand(false));
        rig.SettingsRefresh.Handle(new RefreshWorkoutSettingsCommand());
        while (rig.Plays("thirty-seconds-start").Count() < 2)
        {
            await rig.Pump(TimeSpan.FromMilliseconds(50));
        }

        explanation.Handle(new SaveWarmUpExplanationCommand(true));
        rig.SettingsRefresh.Handle(new RefreshWorkoutSettingsCommand());
        await rig.PumpUntilDone(run, Limit);

        Assert.That(Told(rig), Is.EqualTo(Parts.Take(5)));
    }

    [Category(ManualOnlyCategory)]
    [Test]
    public async Task SettingOffDuringTheLeadIn_IsAppliedWhenWarmUpBegins()
    {
        var explanation = new WarmUpExplanationService(new InMemorySettings());
        var rig = ExecutionTestRig.WithWarmUpExplanation(explanation: explanation);
        var run = rig.Engine.Handle(new StartWorkoutCommand(Plan(2)));
        await rig.PumpUntilCue("get-ready", run, TimeSpan.FromSeconds(10));
        Assert.That(rig.Control.Handle(new PauseWorkoutCommand()), Is.True);

        explanation.Handle(new SaveWarmUpExplanationCommand(false));
        rig.SettingsRefresh.Handle(new RefreshWorkoutSettingsCommand());
        rig.Control.Handle(new ResumeWorkoutCommand());
        await rig.PumpUntilDone(run, Limit);

        Assert.That(Told(rig), Is.Empty);
    }

    [Test]
    public async Task APartThatEndsLate_DelaysNeitherAlmostThereNorTheNextExercise()
    {
        var rig = await RunAsync(ExecutionTestRig.WithWarmUpExplanation(new Dictionary<string, int> { [Parts[0]] = 22000 }), Plan(2));

        Assert.Multiple(() =>
        {
            Assert.That(Seconds(rig, "almost-there") - Seconds(rig, "jumping-jacks"), Is.EqualTo(25).Within(0.5));
            Assert.That(Seconds(rig, "thirty-seconds-start", 1) - Seconds(rig, "thirty-seconds-start"), Is.EqualTo(30).Within(0.6));
        });
    }

    /// <summary>Resumes a workout whose first warm-up exercise (block 0) was interrupted after <paramref name="secondsDone"/> and runs it to the end.</summary>
    private static async Task<ExecutionTestRig> ResumeAsync(ExecutionTestRig rig, double secondsDone)
    {
        var done = TimeSpan.FromSeconds(secondsDone);
        var checkpoint = new WorkoutCheckpoint("w1", DateTimeOffset.UnixEpoch, 0, WorkoutExecutionState.Active, true, done, 0, done, done, 100, []);
        var run = rig.Engine.Handle(new StartWorkoutCommand(Plan(2), checkpoint));
        rig.Control.Handle(new ResumeWorkoutCommand());
        await rig.PumpUntilDone(run, Limit);
        return rig;
    }

    [TestCase(1.0)]
    [TestCase(29.0)]
    public async Task ARecoveredWarmUp_StartsTheTalkOverAndKeepsTheExerciseOnTime(double secondsDone)
    {
        var rig = await ResumeAsync(ExecutionTestRig.WithWarmUpExplanation(), secondsDone);

        Assert.Multiple(() =>
        {
            Assert.That(Told(rig).FirstOrDefault(), Is.EqualTo(Parts[0]));
            // The second exercise starts when the first one's slot ends, counted from the "get ready" that ends before the clock starts.
            var clockStart = rig.Player.Plays[0].End!.Value.TotalSeconds;
            var lastAnnouncement = rig.Plays("thirty-seconds-start").Last().Start.TotalSeconds;
            Assert.That(lastAnnouncement - clockStart, Is.EqualTo(30 - secondsDone + 0.4).Within(0.5));
        });
    }

    [Test]
    public async Task ARecoveredExerciseWithNoRoomForAPart_StillMakesItsTimeCall()
    {
        var rig = await ResumeAsync(ExecutionTestRig.WithWarmUpExplanation(new Dictionary<string, int> { [Parts[0]] = 20000 }), 15);

        Assert.That(TimeCallsInTheWarmUp(rig), Does.Contain("ten-seconds-left"));
    }

    [Category(ManualOnlyCategory)]
    [Test]
    public async Task ASouthpaw_HearsTheSameStanceGuidanceAsAnOrthodoxFighter()
    {
        var stances = new FighterStanceService(new InMemorySettings());
        stances.Handle(new SaveFighterStanceCommand(FighterStance.Southpaw));

        var rig = await RunAsync(ExecutionTestRig.WithWarmUpExplanation(stance: stances), Plan(6));

        Assert.That(Told(rig), Is.EqualTo(PureWarmUpExplanation.Parts().Select(k => k.Name)));
    }

    [Test]
    public async Task AStopDuringAPart_CutsItOff()
    {
        var rig = ExecutionTestRig.WithWarmUpExplanation(new Dictionary<string, int> { [Parts[0]] = 4000 });
        var run = rig.Engine.Handle(new StartWorkoutCommand(Plan()));
        await rig.PumpUntilCue(Parts[0], run, TimeSpan.FromSeconds(10));

        rig.Control.Handle(new RequestStopCommand());
        rig.Control.Handle(new ConfirmStopCommand());
        await rig.PumpUntilDone(run, Limit);

        Assert.Multiple(() =>
        {
            Assert.That(rig.Plays(Parts[0]).Single().Cancelled, Is.True);
            Assert.That(Told(rig), Has.Length.EqualTo(1));
        });
    }

    [Test]
    public async Task ASkippedWarmUp_SaysNothingMore()
    {
        var rig = ExecutionTestRig.WithWarmUpExplanation();
        var run = rig.Engine.Handle(new StartWorkoutCommand(Plan()));
        await rig.PumpUntilCue(Parts[0], run, TimeSpan.FromSeconds(10));

        rig.Control.Handle(new SkipSegmentCommand());
        await rig.PumpUntilDone(run, Limit);

        Assert.Multiple(() =>
        {
            Assert.That(Told(rig), Is.EqualTo(Parts.Take(1)));
            Assert.That(rig.Plays(Parts[0]).Single().Cancelled, Is.True);
            Assert.That(rig.Plays("almost-there"), Is.Empty);
        });
    }
}
