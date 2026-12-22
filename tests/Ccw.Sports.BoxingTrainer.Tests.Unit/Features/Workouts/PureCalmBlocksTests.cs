using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Workouts;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Workouts;

/// <summary>Every warm-up is drawn for the current draw, and stored workouts whose cool-down still calls strikes get a calm one.</summary>
[TestFixture]
public sealed class PureCalmBlocksTests
{
    private static readonly string[] Without = ["jumping-jacks", "high-knees", "butt-kicks", "side-shuffles"];

    private static RoundPlan Fighting(string id, int rest) => WorkoutPlanFixtures.Round(id, 120, rest, WorkoutPlanFixtures.CalledDrill($"{id}-d"));

    [Test]
    public void Apply_PlaysAnAuthoredWorkoutAsWritten()
    {
        var authored = WorkoutPlanFixtures.Workout(warmUp: Fighting("warmup", 20), coolDown: Fighting("cooldown", 0),
            generatorVersion: WorkoutPlan.AuthoredGeneratorVersion);

        Assert.That(PureCalmBlocks.Apply(authored, [], 3), Is.SameAs(authored));
    }

    [Test]
    public void Apply_UsesStableSeedForTheGeneratedBlockId()
    {
        var old = WorkoutPlanFixtures.Workout(warmUp: Fighting("warmup", 20));
        var plan = PureCalmBlocks.Apply(old, []);
        Assert.That(plan.Id, Is.EqualTo("w1\u001fcalmb1a84685"));
    }

    [Test]
    public void Apply_ReplacesFightingBlocksAndKeepsTheRounds()
    {
        var old = WorkoutPlanFixtures.Workout(warmUp: Fighting("warmup", 20), coolDown: Fighting("cooldown", 0));

        var plan = PureCalmBlocks.Apply(old, []);

        Assert.Multiple(() =>
        {
            Assert.That(plan.Rounds, Is.EqualTo(old.Rounds));
            Assert.That(plan.WarmUp!.Drills.SelectMany(d => d.Techniques).Select(t => t.Category), Has.All.EqualTo(TechniqueCategory.WarmUp));
            Assert.That(plan.WarmUp.RestAfter, Is.EqualTo(TimeSpan.FromSeconds(20)));
            Assert.That(plan.CoolDown!.Drills.SelectMany(d => d.Techniques).Select(t => t.Category), Has.All.EqualTo(TechniqueCategory.CoolDown));
            Assert.That(plan.Id, Is.Not.EqualTo(old.Id), "a checkpoint of the old blocks is not resumed");
            Assert.That(PureOptionalBlocks.SourceId(plan.Id), Is.EqualTo(old.Id));
            Assert.That(PureOptionalBlocks.SourceId(PureOptionalBlocks.Apply(plan, false, false).Id), Is.EqualTo(old.Id));
            Assert.That(PureCalmBlocks.Apply(old, []), Is.EqualTo(plan), "the same workout every time it is opened");
        });
    }

    [Test]
    public void Apply_PlansAgainACoolDownStoredWithTimeForAnnouncements()
    {
        var current = PureCalmBlocks.Apply(WorkoutPlanFixtures.Workout(coolDown: Fighting("cooldown", 0)), []).CoolDown!;
        var stored = new RoundPlan(current.Id, current.Focus, TimeSpan.FromSeconds(33 * current.Drills.Length), current.Drills, current.RelativeDifficulty, current.RestAfter);

        var plan = PureCalmBlocks.Apply(WorkoutPlanFixtures.Workout(coolDown: stored), []);

        Assert.That(plan.CoolDown!.Duration, Is.EqualTo(TimeSpan.FromSeconds(30 * plan.CoolDown.Drills.Length)));
    }

    [Test]
    public void Apply_LeavesACalmWorkoutAsItIs()
    {
        var calm = PureCalmBlocks.Apply(WorkoutPlanFixtures.Workout(warmUp: Fighting("warmup", 20), coolDown: Fighting("cooldown", 0)), []);
        var bare = WorkoutPlanFixtures.Workout();

        Assert.Multiple(() =>
        {
            Assert.That(PureCalmBlocks.Apply(calm, []), Is.SameAs(calm), "the same draw changes nothing");
            Assert.That(PureCalmBlocks.Apply(bare, []), Is.SameAs(bare));
        });
    }

    [Test]
    public void Apply_DrawsAnotherWarmUpForAnotherDraw_AndTheSameForTheSame()
    {
        var calm = PureCalmBlocks.Apply(WorkoutPlanFixtures.Workout(warmUp: Fighting("warmup", 20)), []);

        var next = PureCalmBlocks.Apply(calm, [], 1);

        Assert.Multiple(() =>
        {
            Assert.That(next.WarmUp, Is.Not.EqualTo(calm.WarmUp));
            Assert.That(next.Id, Is.Not.EqualTo(calm.Id));
            Assert.That(PureOptionalBlocks.SourceId(next.Id), Is.EqualTo(PureOptionalBlocks.SourceId(calm.Id)));
            Assert.That(PureCalmBlocks.Apply(next, [], 1), Is.SameAs(next));
            Assert.That(PureCalmBlocks.Apply(next, []), Is.EqualTo(calm), "the draw alone decides, not what the plan held before");
        });
    }

    [Test]
    public void Apply_GivesOtherExercisesAnotherId()
    {
        var old = WorkoutPlanFixtures.Workout(warmUp: Fighting("warmup", 20));

        var all = PureCalmBlocks.Apply(old, []);
        var fewer = PureCalmBlocks.Apply(old, Without);

        Assert.Multiple(() =>
        {
            Assert.That(fewer.Id, Is.Not.EqualTo(all.Id), "a checkpoint is not resumed on other exercises");
            Assert.That(PureOptionalBlocks.SourceId(fewer.Id), Is.EqualTo(old.Id));
        });
    }

    [Test]
    public void Apply_KeepsTheBlockIds_SoRoundsCalledLikeABlockDoNotClash()
    {
        var old = WorkoutPlanFixtures.Workout([WorkoutPlanFixtures.Round("warmup", 180, 0)], warmUp: Fighting("intro", 20), coolDown: Fighting("outro", 0));

        var plan = PureCalmBlocks.Apply(old, []);

        Assert.That((plan.WarmUp!.Id, plan.CoolDown!.Id), Is.EqualTo(("intro", "outro")));
    }

    [Test]
    public void Apply_HonoursExcludedExercises()
    {
        var plan = PureCalmBlocks.Apply(WorkoutPlanFixtures.Workout(warmUp: Fighting("warmup", 20)), Without);

        Assert.That(plan.WarmUp!.Drills.SelectMany(d => d.Techniques).Select(t => t.TechniqueId), Has.No.Member("jumping-jacks").And.No.Member("high-knees"));
    }
}
