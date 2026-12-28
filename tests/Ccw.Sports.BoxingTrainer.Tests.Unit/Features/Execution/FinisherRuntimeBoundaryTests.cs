using Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;
using Ccw.Sports.BoxingTrainer.Application.Features.Audio.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Audio.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Execution.Commands;
using Ccw.Sports.BoxingTrainer.Domain.Audio;
using Ccw.Sports.BoxingTrainer.Domain.Execution;
using Ccw.Sports.BoxingTrainer.Domain.Generation;
using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Execution;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Workouts;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Execution;

/// <summary>Checks that a finisher skips a combination when no complete call fits the remaining time.</summary>
[TestFixture]
public sealed class FinisherRuntimeBoundaryTests
{
    private const string ManualOnlyCategory = "ManualOnly";
    private static readonly TimeSpan Limit = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan LegacyCommandInterval = ReferenceTimings.MovePauseHeardAs(460);

    private static DrillPlan Call(string id) =>
        new(id, WorkoutObjective.Technique, DrillExecutionMode.CalledCombination,
            [WorkoutPlanFixtures.Jab(), WorkoutPlanFixtures.Cross()], TimeSpan.FromSeconds(2), LegacyCommandInterval,
            performTime: ReferenceTimings.Lasting(3));

    // The first finisher call changes from the preceding two-move combination; later finisher repetitions do not change it.
    private static DrillPlan Finisher() =>
        new("finisher", WorkoutObjective.Technique, DrillExecutionMode.CalledCombination,
            [WorkoutPlanFixtures.Jab(), WorkoutPlanFixtures.Cross(), WorkoutPlanFixtures.RearLowKick()],
            TimeSpan.FromSeconds(30), LegacyCommandInterval, isFinisher: true, performTime: ReferenceTimings.Lasting(3));

    private static WorkoutPlan Plan(int seconds, params DrillPlan[] drills) =>
        WorkoutPlanFixtures.Workout([WorkoutPlanFixtures.Round("r1", seconds, 0, drills)]);

    [Category(ManualOnlyCategory)]
    [Test]
    public async Task Finisher_SkipsACombinationWhenNoWholeCallFits()
    {
        var rig = await RunWorkoutAsync();
        var result = await MeasureBoundaryAsync(rig);

        Assert.Multiple(() =>
        {
            Assert.That(result.JabCount, Is.GreaterThan(0), "the finisher called at least one complete combination");
            Assert.That(result.JabCount, Is.EqualTo(result.KickCount), "each finisher jab belongs to a complete call ending in its kick");
            Assert.That(result.CrossCount, Is.EqualTo(result.KickCount), "each finisher call includes its cross");
            Assert.That(result.Available, Is.LessThan(result.TwoMoveEstimate), $"the repeated finisher call has no time for even a shortened announcement; actual two-move speech is {result.TwoMoveActual}");
            Assert.That(result.Available, Is.LessThan(result.ThreeMoveEstimate), $"the repeated finisher call has no time for its complete announcement; actual three-move speech is {result.ThreeMoveActual}; last kick ends {result.LastKickEnd}; next call at {result.NextCallOpportunity}; round ends {result.RoundEnd}; perform interval {result.Perform}");
            Assert.That(result.OverlapDetected, Is.False);
        });
    }

    private static async Task<ExecutionTestRig> RunWorkoutAsync()
    {
        // Longer recordings leave a tight final window for the effect and the next complete call.
        var rig = new ExecutionTestRig(new Dictionary<string, int>
        {
            ["jab"] = 2_000,
            ["cross"] = 2_000,
            ["right-low-kick"] = 2_000,
        });
        rig.Player.EffectDuration = PureAudioEffect.Duration(AudioEffectCue.CombinationChange);
        // The two-second-shorter round keeps the final repeated-call boundary tight after the one transition into the finisher.
        await rig.PumpUntilDone(rig.Engine.Handle(new StartWorkoutCommand(Plan(38, Call("a"), Finisher()))), Limit, TimeSpan.FromMilliseconds(10));
        return rig;
    }

    private static async Task<BoundaryResult> MeasureBoundaryAsync(ExecutionTestRig rig)
    {
        var finisherAnnouncement = TimeSpan.FromSeconds(rig.Plays("finisher").Single().Start.TotalSeconds);
        var roundEnd = TimeSpan.FromSeconds(rig.Player.Plays.First(p => p.Key.Name is "round-start" or "round-middle-go" or "round-middle-next" or "last-round" || p.Key.Name.StartsWith("round-number-", StringComparison.Ordinal)).Start.TotalSeconds + 38);
        var jabs = rig.Plays("jab").Where(p => p.Start >= finisherAnnouncement).ToArray();
        var crosses = rig.Plays("cross").Where(p => p.Start >= finisherAnnouncement).ToArray();
        var kicks = rig.Plays("right-low-kick").Where(p => p.Start >= finisherAnnouncement).ToArray();
        var lastKick = kicks[^1];
        var lastKickEnd = lastKick.End ?? throw new AssertionException("The final finisher kick must complete before round end.");
        var perform = PureCommandSchedule.CombinationPerformWait(
            [TechniqueCatalog.Default.Get("jab"), TechniqueCatalog.Default.Get("cross"), TechniqueCatalog.Default.Get("rear-low-kick")],
            SkillLevel.Beginner, PerformanceTimeMultiplier.DefaultPercent, 100);
        var nextCallOpportunity = lastKickEnd + perform;
        var availableForAnotherCall = roundEnd - (nextCallOpportunity + perform);
        var speed = PureSpeechSpeed.Commands(100);
        var actualTwoMoveSpeech = crosses[^1].End!.Value - jabs[^1].Start;
        var actualThreeMoveSpeech = lastKick.End.Value - jabs[^1].Start;
        var estimatedTwoMoveSpeech = await rig.Audio.Handle(new EstimateCueQuery([jabs[^1].Key, crosses[^1].Key], TimeSpan.Zero, speed), CancellationToken.None)
            ?? throw new AssertionException("The voice pack must estimate a valid shortened cue.");
        var estimatedThreeMoveSpeech = await rig.Audio.Handle(new EstimateCueQuery([jabs[^1].Key, crosses[^1].Key, lastKick.Key], TimeSpan.Zero, speed), CancellationToken.None)
            ?? throw new AssertionException("The voice pack must estimate a valid complete cue.");

        return new BoundaryResult(jabs.Length, crosses.Length, kicks.Length, availableForAnotherCall,
            estimatedTwoMoveSpeech, estimatedThreeMoveSpeech, actualTwoMoveSpeech, actualThreeMoveSpeech,
            lastKickEnd, nextCallOpportunity, roundEnd, perform, rig.Player.OverlapDetected);
    }

    private sealed record BoundaryResult(int JabCount, int CrossCount, int KickCount, TimeSpan Available,
        TimeSpan TwoMoveEstimate, TimeSpan ThreeMoveEstimate, TimeSpan TwoMoveActual, TimeSpan ThreeMoveActual,
        TimeSpan LastKickEnd, TimeSpan NextCallOpportunity, TimeSpan RoundEnd, TimeSpan Perform, bool OverlapDetected);
}
