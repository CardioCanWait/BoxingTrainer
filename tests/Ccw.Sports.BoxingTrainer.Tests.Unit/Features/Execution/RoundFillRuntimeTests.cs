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
    private const string ManualOnlyCategory = "ManualOnly";
    private const int RecordingMilliseconds = 900;

    // The time to perform plus one spoken line; a round that ran out of calls is silent for a minute or more.
    private static readonly TimeSpan LongestExpectedWait = TimeSpan.FromSeconds(8);

    [Category(ManualOnlyCategory)]
    [TestCase(SkillLevel.Beginner, 1)]
    [TestCase(SkillLevel.Beginner, 2)]
    [TestCase(SkillLevel.Intermediate, 1)]
    [TestCase(SkillLevel.Intermediate, 2)]
    [TestCase(SkillLevel.Advanced, 1)]
    [TestCase(SkillLevel.Advanced, 2)]
    public async Task AtTheNormalPace_CallsGoOnUntilTheFinisher(SkillLevel skill, int seed)
    {
        var round = Generate(skill, seed);
        var plays = await Play(round);

        var finisherAnnounced = plays.First(p => p.Name == "finisher").Start;
        var moves = plays.Where(p => p.Category == AudioFragmentCategory.Technique && p.Start < finisherAnnounced).Select(p => p.Start).ToList();
        var longest = moves.Skip(1).Append(finisherAnnounced).Zip(moves, (next, previous) => next - previous).Max();
        TestContext.Out.WriteLine($"{skill} {seed}: longest wait {longest.TotalSeconds:0.0} s, {(finisherAnnounced - moves[^1]).TotalSeconds:0.0} s from the last move to the finisher");
        Assert.That(longest, Is.LessThan(LongestExpectedWait));
    }

    private static RoundPlan Generate(SkillLevel skill, int seed)
    {
        var matrix = TransitionMatrix.Create(TechniqueCatalog.Default, SportRuleset.Boxing, skill);
        var options = new GenerationOptions(matrix, WorkoutObjective.Technique, 5, seed, null, allowConditioning: false);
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
