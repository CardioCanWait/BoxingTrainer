using Ccw.Sports.BoxingTrainer.Application.Features.Execution.Commands;
using Ccw.Sports.BoxingTrainer.Domain.Audio;
using Ccw.Sports.BoxingTrainer.Domain.Execution;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Workouts;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Execution;

/// <summary>The tone the engine asks for in each part of a running workout, with a voice pack that records every tone.</summary>
[TestFixture]
public sealed class CoachToneRuntimeTests
{
    private const string ManualOnlyCategory = "ManualOnly";
    private static readonly TimeSpan Limit = TimeSpan.FromMinutes(10);

    private static RoundPlan CalledRound(string id, int seconds, int rest = 0)
    {
        var calls = Enumerable.Range(0, seconds / 2).Select(i => new DrillPlan($"{id}-c{i}", WorkoutObjective.Technique, DrillExecutionMode.CalledCombination,
            [WorkoutPlanFixtures.Jab()], TimeSpan.FromSeconds(2), TimeSpan.FromMilliseconds(400), performTime: ReferenceTimings.Lasting(3)));
        return WorkoutPlanFixtures.Round(id, seconds, rest, [.. calls]);
    }

    private static IEnumerable<VoiceTone?> Tones(ExecutionTestRig rig, string name) => rig.Plays(name).Select(p => p.Key.Tone);

    [Category(ManualOnlyCategory)]
    [Test]
    public async Task EachPartOfTheWorkoutHasItsTone()
    {
        var rig = ExecutionTestRig.WithEveryTone();
        var plan = WorkoutPlanFixtures.Workout([CalledRound("r1", 90, 60), CalledRound("r2", 40)], warmUp: CalledRound("w", 40, 20), coolDown: CalledRound("c", 90));

        await rig.PumpUntilDone(rig.Engine.Handle(new StartWorkoutCommand(plan)), Limit);

        var roundStart = rig.Plays("round-start").First().Start;
        var firstRoundEnd = roundStart + TimeSpan.FromSeconds(89);
        var coolDownStart = rig.Plays("round-end").Last().Start + TimeSpan.FromSeconds(1);
        var closing = rig.Plays("workout-complete").Single().Start;
        Assert.Multiple(() =>
        {
            Assert.That(Tones(rig, "get-ready"), Is.EqualTo(new VoiceTone?[] { VoiceTone.Normal }));
            Assert.That(rig.Player.Plays.Where(p => p.Start < roundStart).Select(p => p.Key.Tone), Is.All.EqualTo(VoiceTone.Normal), "warm-up and its rest");
            Assert.That(rig.Plays("round-start").Select(p => p.Key.Tone), Is.All.EqualTo(VoiceTone.Energetic));
            Assert.That(rig.Plays("jab").Where(p => p.Start > roundStart && p.Start < firstRoundEnd).Select(p => p.Key.Tone), Is.All.EqualTo(VoiceTone.Energetic));
            Assert.That(rig.Plays("one-minute-left").First(p => p.Start > roundStart).Key.Tone, Is.EqualTo(VoiceTone.Normal));
            Assert.That(rig.Plays("ten-seconds-left").First(p => p.Start > roundStart).Key.Tone, Is.EqualTo(VoiceTone.Energetic));
            Assert.That(Tones(rig, "rest-start"), Is.All.EqualTo(VoiceTone.Normal));
            Assert.That(Tones(rig, "last-round"), Is.EqualTo(new VoiceTone?[] { VoiceTone.Normal }));
            Assert.That(rig.Player.Plays.Where(p => p.Start > coolDownStart && p.Start < closing).Select(p => p.Key.Tone), Is.All.EqualTo(VoiceTone.Relaxing), "cool-down");
            Assert.That(Tones(rig, "workout-complete"), Is.EqualTo(new VoiceTone?[] { VoiceTone.Normal }));
        });
    }

    [Test]
    public async Task PaceConfirmationDuringARoundIsNormal()
    {
        var rig = ExecutionTestRig.WithEveryTone();
        var run = rig.Engine.Handle(new StartWorkoutCommand(WorkoutPlanFixtures.Workout([CalledRound("r1", 40)])));
        await rig.Pump(TimeSpan.FromSeconds(3));

        rig.Control.Handle(new AdjustPaceCommand(PaceDirection.Slower));
        await rig.PumpUntilDone(run, Limit);

        Assert.That(Tones(rig, "slowing-down"), Is.EqualTo(new VoiceTone?[] { VoiceTone.Normal }));
    }
}
