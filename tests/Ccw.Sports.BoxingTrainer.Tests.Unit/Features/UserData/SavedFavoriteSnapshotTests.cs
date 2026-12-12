using Ccw.Sports.BoxingTrainer.Application.Features.Favorites.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Favorites.Services;
using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using NUnit.Framework;
using static Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Workouts.WorkoutPlanFixtures;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.UserData;

/// <summary>Saved favorites remain exact snapshots when listed or selected.</summary>
[TestFixture]
public sealed class SavedFavoriteSnapshotTests
{
    private InMemoryFavoriteWorkoutsPort _port = null!;
    private FavoriteWorkoutsService _service = null!;

    [SetUp]
    public void SetUp()
    {
        _port = new InMemoryFavoriteWorkoutsPort();
        _service = TestFavoriteWorkouts.Service(_port);
    }

    private static WorkoutPlan LegacyPlan(RoundPlan? warmUp = null) => Workout([Round("r1", 180, 30, Drill("legacy"))], warmUp);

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
        var old = await SavedAsync(LegacyPlan(warmUp: Round("w", 120, 30)));

        var listed = await ListedAsync();
        var found = await _service.Handle(new GetFavoriteWorkoutQuery(old.Id));

        Assert.Multiple(() =>
        {
            Assert.That(listed, Is.EqualTo(old));
            Assert.That(found, Is.EqualTo(old));
            Assert.That(_port.SaveCalls, Is.EqualTo(1), "reads must not rewrite the saved plan");
        });
    }
}
