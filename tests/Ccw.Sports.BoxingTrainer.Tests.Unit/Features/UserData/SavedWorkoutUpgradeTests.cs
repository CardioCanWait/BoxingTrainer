using Ccw.Foundation.Logging.Abstractions;
using Ccw.Sports.BoxingTrainer.Application.Features.Favorites.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Favorites.Services;
using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Workouts;
using NSubstitute;
using NUnit.Framework;
using static Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Workouts.WorkoutPlanFixtures;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.UserData;

/// <summary>Saved workouts of the old repetitive style are rebuilt, with the same shape, as called workouts.</summary>
[TestFixture]
public sealed class SavedWorkoutUpgradeTests
{
    private InMemoryFavoriteWorkoutsPort _port = null!;
    private InMemoryUserPreferencesPort _preferences = null!;
    private IAppLogger _logger = null!;
    private FavoriteWorkoutsService _service = null!;

    [SetUp]
    public void SetUp()
    {
        _port = new InMemoryFavoriteWorkoutsPort();
        _preferences = new InMemoryUserPreferencesPort();
        _logger = Substitute.For<IAppLogger>();
        _service = TestFavoriteWorkouts.Service(_port, preferences: _preferences, logger: _logger);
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
    public async Task OldFavourite_IsRebuiltWithSameShape()
    {
        var old = await SavedAsync(OldPlan(warmUp: Round("w", 120, 30)));

        var rebuilt = await ListedAsync();

        Assert.Multiple(() =>
        {
            Assert.That((rebuilt.Id, rebuilt.Name, rebuilt.SavedAt), Is.EqualTo((old.Id, old.Name, old.SavedAt)));
            Assert.That(rebuilt.Plan.Id, Is.EqualTo("w1-called"), "a checkpoint of the old workout must not resume on the new one");
            Assert.That((rebuilt.Plan.Sport, rebuilt.Plan.Objective, rebuilt.Plan.SkillLevel, rebuilt.Plan.TrainingMode, rebuilt.Plan.Intensity),
                Is.EqualTo((old.Plan.Sport, old.Plan.Objective, old.Plan.SkillLevel, old.Plan.TrainingMode, old.Plan.Intensity)));
            Assert.That(rebuilt.Plan.Rounds.Select(r => r.Duration), Is.EqualTo(old.Plan.Rounds.Select(r => r.Duration)));
            Assert.That(rebuilt.Plan.Rounds.Take(2).Select(r => r.RestAfter), Has.All.EqualTo(TimeSpan.FromSeconds(45)));
            Assert.That(rebuilt.Plan.WarmUp, Is.Not.Null);
            Assert.That(rebuilt.Plan.CoolDown, Is.Null);
            Assert.That(PureWorkoutStyle.NeedsUpgrade(rebuilt.Plan), Is.False);
            Assert.That(rebuilt.Plan.RulesetId, Is.EqualTo("standard"), "an unknown stored ruleset gives way to the sport's own");
        });
    }

    [Test]
    public async Task RebuiltFavourite_IsNotRebuiltAgain()
    {
        await SavedAsync(OldPlan());
        var first = await ListedAsync();
        var saves = _port.SaveCalls;

        var second = await _service.Handle(new GetFavoriteWorkoutQuery("f1"));

        Assert.That(second, Is.EqualTo(first));
        Assert.That(_port.SaveCalls, Is.EqualTo(saves));
    }

    [Test]
    public async Task RebuiltFavourite_UsesEveryWeaponAndLeavesOutTheExcludedTechniques()
    {
        _preferences.Stored = new UserPreferences([CombatSport.Kickboxing], TrainingMode.HeavyBag, excludedTechniqueIds: ["lead-hook"]);
        var punchesOnly = new WorkoutPlan("k1", CombatSport.Kickboxing, "k-1", WorkoutObjective.Technique, SkillLevel.Intermediate, TrainingMode.HeavyBag, 5,
            [Round("r1", 180, 0)]);
        await SavedAsync(punchesOnly);

        var techniques = (await ListedAsync()).Plan.Rounds.SelectMany(r => r.Drills).SelectMany(d => d.Techniques).ToList();

        Assert.That(techniques.Select(t => t.Category), Does.Contain(TechniqueCategory.Kick), "a short old workout was punches only by design");
        Assert.That(techniques.Select(t => t.TechniqueId), Does.Not.Contain("lead-hook"));
    }

    [Test]
    public async Task RebuiltFavourite_KeepsEveryRestAsItWas()
    {
        await SavedAsync(Workout([Round("r1", 180, 30), Round("r2", 180, 90), Round("r3", 180, 60)], warmUp: Round("w", 120, 15)));

        var plan = (await ListedAsync()).Plan;

        Assert.That(plan.Rounds.Select(r => r.RestAfter.TotalSeconds), Is.EqualTo(new[] { 30d, 90d, 60d }));
        Assert.That(plan.WarmUp!.RestAfter, Is.EqualTo(TimeSpan.FromSeconds(15)));
    }

    [Test]
    public async Task FavouriteWithRoundsOfDifferentLengths_StaysAsItIs()
    {
        var old = await SavedAsync(Workout([Round("r1", 180, 30), Round("r2", 120, 0)]));

        Assert.That(await ListedAsync(), Is.EqualTo(old), "the planner cannot give each round its own length");
    }

    [Test]
    public async Task RebuiltFavourite_StoredByAnotherReadMeanwhile_IsNotOverwritten()
    {
        var old = await SavedAsync(OldPlan());
        var winner = new FavoriteWorkout(old.Id, old.SavedAt, CalledWorkout(), old.Name);
        _port.BeforeReplace = () => _port.SaveAsync(winner).GetAwaiter().GetResult();

        Assert.That(await ListedAsync(), Is.EqualTo(winner));
        Assert.That(await _port.FindAsync("f1"), Is.EqualTo(winner));
    }

    [Test]
    public async Task FailedRebuild_KeepsOriginal()
    {
        var tooLong = Workout([.. Enumerable.Range(1, 20).Select(i => Round($"r{i}", 600, 600))]);
        var old = await SavedAsync(tooLong);
        var saves = _port.SaveCalls;

        Assert.That(await ListedAsync(), Is.EqualTo(old));
        Assert.That(_port.SaveCalls, Is.EqualTo(saves));
        _logger.Received(1).Error(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<Exception>(), Arg.Any<string>(), Arg.Any<string>());
    }

    [Test]
    public async Task RebuiltFavourite_IsShownEvenWhenItCannotBeSaved()
    {
        await SavedAsync(OldPlan());
        _port.SaveFailure = new UserDataStoreException(UserDataStoreError.Unavailable, "down");

        Assert.That((await ListedAsync()).Plan.Id, Is.EqualTo("w1-called"));
    }

    [Test]
    public async Task RebuiltFavourite_RemovedMeanwhile_StaysRemoved()
    {
        await SavedAsync(OldPlan());
        _port.BeforeReplace = () => _port.RemoveAsync("f1").GetAwaiter().GetResult();

        Assert.That(await _service.Handle(new GetFavoriteWorkoutsQuery()), Is.Empty);
        Assert.That(await _port.ListAsync(), Is.Empty);
    }

    [Test]
    public async Task FavouriteStaysAsItIsWhenTheExclusionsCannotBeRead()
    {
        var old = await SavedAsync(OldPlan());
        _preferences.Failure = new UserDataStoreException(UserDataStoreError.Unavailable, "down");

        Assert.That(await ListedAsync(), Is.EqualTo(old), "rebuilding blind could bring back an excluded technique");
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
