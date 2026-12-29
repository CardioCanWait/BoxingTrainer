using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Adaptation;
using Ccw.Sports.BoxingTrainer.Application.Features.Execution.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Audio.Services;
using Ccw.Sports.BoxingTrainer.Domain.Audio;
using Ccw.Sports.BoxingTrainer.Domain.Execution;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Support;
using NUnit.Framework;
using static Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Execution.WorkoutRunFixtures;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Execution;

/// <summary>Live pacing and the spoken cue style of the workout execution service, on a virtual clock.</summary>
[TestFixture]
public sealed class WorkoutPacingTests
{
    private static async Task<(ExecutionTestRig Rig, Primitives.Features.Execution.WorkoutRunSummary Summary)> RunWithTwoFasterPressesAsync()
    {
        var rig = new ExecutionTestRig();
        var run = rig.Engine.Handle(new StartWorkoutCommand(Plan(SimpleRound("r1", 20))));
        await rig.Pump(TimeSpan.FromSeconds(3));
        Assert.That(rig.Control.Handle(new AdjustPaceCommand(PaceDirection.Faster)), Is.EqualTo(120));
        Assert.That(rig.Control.Handle(new AdjustPaceCommand(PaceDirection.Faster)), Is.EqualTo(140));
        return (rig, await rig.PumpUntilDone(run, Limit));
    }

    [Test]
    public async Task ANewWorkoutStartsAtThePaceTheAnswersSettledOn_AndRecordsThePaceItFinishedWith()
    {
        var rig = new ExecutionTestRig();
        var engine = rig.EngineStartingFrom(AdaptationFixtures.Service(startingPace: 90));
        var run = engine.Handle(new StartWorkoutCommand(Plan(SimpleRound("r1", 20))));
        await rig.Pump(TimeSpan.FromSeconds(3));

        Assert.That(engine.Snapshot!.PacePercent, Is.EqualTo(90));
        Assert.That(rig.Control.Handle(new AdjustPaceCommand(PaceDirection.Faster)), Is.EqualTo(110));
        await rig.PumpUntilDone(run, Limit);

        Assert.That((await rig.History.ListAsync()).Single().FinalPacePercent, Is.EqualTo(110));
    }

    [Test]
    public async Task Faster_ShortensLaterGaps()
    {
        var (rig, _) = await RunWithTwoFasterPressesAsync();
        var calls = rig.Player.Plays.Where(p => p.Key.Category == AudioFragmentCategory.Technique).ToList();
        var gaps = calls.Zip(calls.Skip(1), (a, b) => (b.Start - a.Start).TotalSeconds).ToList();
        Assert.That(gaps.First(), Is.EqualTo(2).Within(0.25));
        Assert.That(gaps.Last(), Is.EqualTo(2 / 1.4).Within(0.08));
    }

    [Test]
    public async Task Faster_KeepsRoundLengthNeverCutsSpeechAndRecordsTheAdjustments()
    {
        var (rig, summary) = await RunWithTwoFasterPressesAsync();
        Assert.That(summary.TrainingElapsed, Is.EqualTo(TimeSpan.FromSeconds(20)).Within(150).Milliseconds);
        Assert.That(rig.Player.Plays.Any(p => p.Cancelled), Is.False);
        Assert.That(summary.PaceAdjustments.Select(a => a.PacePercent), Is.EqualTo(new[] { 120, 140 }));
        Assert.That(summary.PaceAdjustments[0].Offset.TotalSeconds, Is.InRange(2, 4));
    }

    [Test]
    public async Task Slower_StretchesGapsAndIsAppliedToACommandThatIsAlreadyWaiting()
    {
        var rig = new ExecutionTestRig();
        var run = rig.Engine.Handle(new StartWorkoutCommand(Plan(SimpleRound("r1", 20))));
        await rig.Pump(TimeSpan.FromSeconds(3));
        Assert.That(rig.Control.Handle(new AdjustPaceCommand(PaceDirection.Slower)), Is.EqualTo(80));
        Assert.That(rig.Control.Handle(new AdjustPaceCommand(PaceDirection.Slower)), Is.EqualTo(60));
        await rig.PumpUntilDone(run, Limit);

        var calls = rig.Player.Plays.Where(p => p.Key.Category == AudioFragmentCategory.Technique).ToList();
        var last = (calls[^1].Start - calls[^2].Start).TotalSeconds;
        Assert.That(last, Is.EqualTo(2 / 0.6).Within(0.3));
    }

    [Test]
    public async Task PaceChangeIsRefusedOutsideTrainingAndBelowTheSlowestStep()
    {
        var rig = new ExecutionTestRig();
        Assert.That(rig.Control.Handle(new AdjustPaceCommand(PaceDirection.Faster)), Is.Null);
        var run = rig.Engine.Handle(new StartWorkoutCommand(Plan(SimpleRound("r1", 10))));
        Assert.That(rig.Control.Handle(new AdjustPaceCommand(PaceDirection.Faster)), Is.Null, "still preparing");
        await rig.Pump(TimeSpan.FromSeconds(1));
        for (var i = 0; i < 6; i++)
        {
            rig.Control.Handle(new AdjustPaceCommand(PaceDirection.Slower));
        }

        Assert.That(rig.Engine.Snapshot!.PacePercent, Is.EqualTo(20));
        Assert.That(rig.Control.Handle(new AdjustPaceCommand(PaceDirection.Slower)), Is.Null);
        var summary = await rig.PumpUntilDone(run, Limit);
        Assert.That(summary.PaceAdjustments.Select(a => a.PacePercent), Is.EqualTo(new[] { 80, 60, 40, 20 }));
        Assert.That(rig.Control.Handle(new AdjustPaceCommand(PaceDirection.Slower)), Is.Null, "workout is over");
        Assert.Throws<ArgumentNullException>(() => rig.Control.Handle((AdjustPaceCommand)null!));
    }

    [TestCase("numbers", true)]
    [TestCase("names", false)]
    public async Task SavedCueStyle_DecidesWhetherPunchesAreSpokenAsNumbers(string stored, bool expectNumbers)
    {
        var settings = new InMemorySettings();
        settings.Values[VoiceCueSettingsKeys.CueStyle] = stored;
        var rig = new ExecutionTestRig(new VoiceCueStyleService(settings));

        var run = rig.Engine.Handle(new StartWorkoutCommand(Plan(SimpleRound("r1", 20))));
        await rig.PumpUntilDone(run, Limit);

        var spoken = rig.Player.Plays.Where(p => p.Key.Category == AudioFragmentCategory.Technique).Select(p => p.Key.Value).ToList();
        Assert.That(spoken, Is.Not.Empty);
        Assert.That(spoken.Any(k => k.StartsWith("technique.number-", StringComparison.Ordinal)), Is.EqualTo(expectNumbers));
        Assert.That(spoken.Contains("technique.jab"), Is.EqualTo(!expectNumbers));
    }
}
