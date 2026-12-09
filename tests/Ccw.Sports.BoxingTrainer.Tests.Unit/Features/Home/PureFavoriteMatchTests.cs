using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Favorites;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Workouts;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Home;

/// <summary>Lists must find the saved favorite that holds a plan so the star shows as set and can be toggled off.</summary>
[TestFixture]
public sealed class PureFavoriteMatchTests
{
    [Test]
    public void FavoriteIdFor_ReturnsTheIdOfTheFavoriteHoldingAnEqualPlanAndNullOtherwise()
    {
        var plan = WorkoutPlanFixtures.Workout();
        var other = new WorkoutPlan("other", plan.Sport, plan.RulesetId, plan.Objective, plan.SkillLevel, plan.TrainingMode, plan.Intensity, plan.Rounds);
        var favorites = new[] { new FavoriteWorkout("fav-1", new DateTimeOffset(2026, 11, 1, 10, 0, 0, TimeSpan.Zero), plan) };

        Assert.That(PureFavoriteMatch.FavoriteIdFor(favorites, plan), Is.EqualTo("fav-1"));
        Assert.That(PureFavoriteMatch.FavoriteIdFor(favorites, other), Is.Null);
        Assert.That(PureFavoriteMatch.FavoriteIdFor([], plan), Is.Null);
    }
}
