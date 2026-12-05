using Ccw.Sports.BoxingTrainer.Application.Features.Execution.Commands;
using Ccw.Sports.BoxingTrainer.Domain.Audio;
using Ccw.Sports.BoxingTrainer.Domain.Generation;
using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Execution;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Workouts;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Execution;

/// <summary>
/// Whether a generated round of called combinations lasts until its finisher at the normal pace: the generator's planned slots and the engine's timing are run
/// together, with technique recordings about as long as the shipped ones.
/// </summary>
[TestFixture]
public sealed class RoundFillRuntimeTests
{
    private const int RecordingMilliseconds = 900;

    [TestCase(SkillLevel.Beginner)]
    [TestCase(SkillLevel.Intermediate)]
    [TestCase(SkillLevel.Advanced)]
    public async Task AtTheNormalPace_CallsGoOnUntilTheFinisher(SkillLevel skill)
    {
        var round = Generate(skill);
        var plays = await Play(round);

        var finisherAnnounced = plays.First(p => p.Name == "finisher").Start;
        var lastMove = plays.Last(p => p.Category == AudioFragmentCategory.Technique && p.Start < finisherAnnounced).Start;
        TestContext.Out.WriteLine($"{skill}: {(finisherAnnounced - lastMove).TotalSeconds:0.0} s from the last move to the finisher");
        Assert.That(finisherAnnounced - lastMove, Is.LessThan(TimeSpan.FromSeconds(15)));
    }

    private static RoundPlan Generate(SkillLevel skill)
    {
        var matrix = TransitionMatrix.Create(TechniqueCatalog.Default, SportRuleset.Boxing, skill);
        var options = new GenerationOptions(matrix, WorkoutObjective.Technique, 5, 1, null, allowConditioning: false);
        return new CalledRoundGenerator(options).Generate("r1", TimeSpan.FromSeconds(180), TimeSpan.Zero, firstOfSeveral: false);
    }

    private static async Task<List<(string Name, AudioFragmentCategory Category, TimeSpan Start)>> Play(RoundPlan round)
    {
        var spoken = round.Drills.SelectMany(d => PureDrillCuePlan.Create(d, default, default).Units[0]).Distinct().ToArray();
        var rig = ExecutionTestRig.WithRecordings(spoken, RecordingMilliseconds);
        await rig.PumpUntilDone(rig.Engine.Handle(new StartWorkoutCommand(WorkoutPlanFixtures.Workout([round]))), TimeSpan.FromMinutes(5));
        return [.. rig.Player.Plays.Select(p => (p.Key.Name, p.Key.Category, p.Start))];
    }
}
