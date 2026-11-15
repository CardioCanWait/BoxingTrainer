using Ccw.Sports.BoxingTrainer.Domain.Recommendations;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Recommendations;

[TestFixture]
public sealed class WorkoutRecommendationTests
{
    private static WorkoutRecommendationSpec Spec(int intensity = 5, int pace = 100, IEnumerable<string>? excluded = null) =>
        new(CombatSport.Boxing, "standard", WorkoutObjective.Technique, SkillLevel.Beginner, TrainingMode.HeavyBag, intensity, 3, pace, 3, TimeSpan.FromMinutes(2), TimeSpan.FromMinutes(1), excluded);

    [TestCase(0, 100)]
    [TestCase(11, 100)]
    [TestCase(5, 69)]
    [TestCase(5, 131)]
    public void Spec_OutOfRangeDial_Throws(int intensity, int pace) =>
        Assert.Throws<DomainValidationException>(() => Spec(intensity, pace));

    [Test]
    public void Spec_NormalizesExcludedIds() =>
        Assert.That(Spec(excluded: [" b ", "a", "b"]).ExcludedTechniqueIds, Is.EqualTo(new[] { "a", "b" }));

    [Test]
    public void Spec_EqualityIsStructural() =>
        Assert.That(Spec(excluded: ["a"]), Is.EqualTo(Spec(excluded: ["a"])));

    [Test]
    public void Recommendation_NeedsGenerationWithAPlan_Throws() =>
        Assert.Throws<DomainValidationException>(() => new WorkoutRecommendation(RecommendationSource.NeedsGeneration, RecommendationReason.NotTrainedYet, Spec(), Features.Workouts.WorkoutPlanFixtures.Workout()));

    [TestCase(RecommendationSource.Starter)]
    [TestCase(RecommendationSource.Curated)]
    public void Recommendation_ReadyPlanSourceWithoutAPlan_Throws(RecommendationSource source) =>
        Assert.Throws<DomainValidationException>(() => new WorkoutRecommendation(source, RecommendationReason.NotTrainedYet, Spec(), null));
}
