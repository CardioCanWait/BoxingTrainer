using Ccw.Sports.BoxingTrainer.Application.Features.Favorites.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Favorites.Services;
using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Workouts;
using NUnit.Framework;
using static Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Workouts.WorkoutPlanFixtures;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.UserData;

/// <summary>Saved workouts remain exact snapshots when listed or selected.</summary>
[TestFixture]
public sealed class SavedWorkoutUpgradeTests
{
    private InMemoryFavoriteWorkoutsPort _port = null!;
    private FavoriteWorkoutsService _service = null!;

    [SetUp]
    public void SetUp()
    {
        _port = new InMemoryFavoriteWorkoutsPort();
        _service = TestFavoriteWorkouts.Service(_port);
    }

    private static WorkoutPlan OldPlan(RoundPlan? warmUp = null, int roundSeconds = 180) =>
        Workout([Round("r1", roundSeconds, 45), Round("r2", roundSeconds, 45), Round("r3", roundSeconds, 0)], warmUp);

    private async Task<FavoriteWorkout> SavedAsync(WorkoutPlan plan)
    {
        var favorite = new FavoriteWorkout("f1", UserDataFixtures.Noon, plan, "Mine");
        await _port.SaveAsync(favorite);
        return favorite;
    }

    private async Task<FavoriteWorkout> ListedAsync() => (await _service.Handle(new GetFavoriteWorkoutsQuery())).Single();

    [Test]
    public async Task StoredFavorite_IsReturnedWithoutRegeneration()
    {
        var old = await SavedAsync(OldPlan(warmUp: Round("w", 120, 30)));

        var listed = await ListedAsync();
        var found = await _service.Handle(new GetFavoriteWorkoutQuery(old.Id));

        Assert.Multiple(() =>
        {
            Assert.That(listed, Is.EqualTo(old));
            Assert.That(found, Is.EqualTo(old));
            Assert.That(_port.SaveCalls, Is.EqualTo(1), "reads must not rewrite the saved plan");
        });
    }

    [Test]
    public void RebuildSeed_IsTheStoredOneOrDerivedStably()
    {
        var stored = new WorkoutPlan("s", CombatSport.Boxing, "standard", WorkoutObjective.Technique, SkillLevel.Beginner, TrainingMode.HeavyBag, 4,
            [Round()], randomSeed: 42);

        Assert.Multiple(() =>
        {
            Assert.That(PureWorkoutStyle.RebuildRequest(stored, "f1", []).Seed, Is.EqualTo(42));
            Assert.That(PureWorkoutStyle.RebuildRequest(OldPlan(), "f1", []).Seed, Is.EqualTo(PureWorkoutStyle.RebuildRequest(OldPlan(), "f1", []).Seed));
            Assert.That(PureWorkoutStyle.RebuildRequest(OldPlan(), "f2", []).Seed, Is.Not.EqualTo(PureWorkoutStyle.RebuildRequest(OldPlan(), "f1", []).Seed));
        });
    }

    [Test]
    public void NeedsUpgrade_RecognisesRepetitionAndLongBlocks()
    {
        static WorkoutPlan With(DrillPlan drill) => Workout([Round("r1", 120, 0, drill)]);
        static DrillPlan Timed(int seconds) => new("x", WorkoutObjective.Technique, DrillExecutionMode.Conditioning, [Jab()], TimeSpan.FromSeconds(seconds), TimeSpan.FromSeconds(1));

        static DrillPlan Finisher(int seconds) => new("f", WorkoutObjective.Technique, DrillExecutionMode.CalledCombination, [Jab(), Cross()],
            TimeSpan.FromSeconds(seconds), TimeSpan.FromMilliseconds(450), isFinisher: true, performTime: TimeSpan.FromSeconds(4));

        Assert.Multiple(() =>
        {
            foreach (var mode in new[] { DrillExecutionMode.IndividualCommands, DrillExecutionMode.ContinuousSequence, DrillExecutionMode.CoachPacedRepetition, DrillExecutionMode.TimedSelfPacedRepetition })
            {
                Assert.That(PureWorkoutStyle.NeedsUpgrade(With(Drill("d", mode))), Is.True, mode.ToString());
            }

            Assert.That(PureWorkoutStyle.NeedsUpgrade(With(Timed(31))), Is.True);
            Assert.That(PureWorkoutStyle.NeedsUpgrade(With(Timed(30))), Is.False);
            Assert.That(PureWorkoutStyle.NeedsUpgrade(With(Finisher(31))), Is.True);
            Assert.That(PureWorkoutStyle.NeedsUpgrade(With(Finisher(30))), Is.False);
        });
    }

    [Test]
    public void NeedsUpgrade_InspectsWarmUpAndCoolDownDrills()
    {
        var repeated = Drill("warm-repeat", DrillExecutionMode.IndividualCommands);
        var warmUp = Round("warm-up", 120, 0, repeated);
        var round = Round("main", 120, 0, CalledDrill("main-call"));
        var coolDown = Round("cool-down", 120, 0, Timed(31));

        Assert.Multiple(() =>
        {
            Assert.That(PureWorkoutStyle.NeedsUpgrade(Workout([round], warmUp)), Is.True, "warm-up drills are included");
            Assert.That(PureWorkoutStyle.NeedsUpgrade(Workout([round], coolDown: coolDown)), Is.True, "cool-down drills are included");
            Assert.That(PureWorkoutStyle.NeedsUpgrade(Workout([round])), Is.False, "optional blocks may be absent");
        });

        static DrillPlan Timed(int seconds) => new("timed", WorkoutObjective.Technique, DrillExecutionMode.Conditioning,
            [Jab()], TimeSpan.FromSeconds(seconds), TimeSpan.FromSeconds(1));
    }
}
