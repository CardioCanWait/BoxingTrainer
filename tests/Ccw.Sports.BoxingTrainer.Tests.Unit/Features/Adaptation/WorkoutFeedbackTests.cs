using Ccw.Sports.BoxingTrainer.Domain.Adaptation;
using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Pure = Ccw.Sports.BoxingTrainer.Primitives.Features.Adaptation;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Adaptation;

[TestFixture]
public sealed class WorkoutFeedbackTests
{
    [TestCase(1)]
    [TestCase(5)]
    [TestCase(10)]
    public void Constructor_ExertionOnScale_IsAccepted(int exertion)
    {
        var feedback = new WorkoutFeedback(" h1 ", exertion, PacingFeedback.Right, DifficultyFeedback.Right);

        Assert.That(feedback.Exertion, Is.EqualTo(exertion));
        Assert.That(feedback.HistoryEntryId, Is.EqualTo("h1"));
    }

    [TestCase(0)]
    [TestCase(11)]
    [TestCase(-3)]
    public void Constructor_ExertionOutsideScale_Throws(int exertion) =>
        Assert.Throws<DomainValidationException>(() => new WorkoutFeedback("h1", exertion, PacingFeedback.Right, DifficultyFeedback.Right));

    [TestCase("")]
    [TestCase("  ")]
    public void Constructor_BlankHistoryEntryId_Throws(string id) =>
        Assert.Throws<DomainValidationException>(() => new WorkoutFeedback(id, 5, PacingFeedback.Right, DifficultyFeedback.Right));

    [Test]
    public void Constructor_UndefinedAnswers_Throw()
    {
        Assert.Throws<DomainValidationException>(() => new WorkoutFeedback("h", 5, (PacingFeedback)99, DifficultyFeedback.Right));
        Assert.Throws<DomainValidationException>(() => new WorkoutFeedback("h", 5, PacingFeedback.Right, (DifficultyFeedback)99));
    }

    [TestCase(EffortFeedback.Easy, WorkoutFeedback.EasyExertion)]
    [TestCase(EffortFeedback.Right, WorkoutFeedback.RightExertion)]
    [TestCase(EffortFeedback.TooHard, WorkoutFeedback.TooHardExertion)]
    public void FromEffort_MapsTheThreePositionsToExertion(EffortFeedback effort, int exertion) =>
        Assert.That(WorkoutFeedback.FromEffort("h1", effort, PacingFeedback.Right, DifficultyFeedback.Right).Exertion, Is.EqualTo(exertion));

    [Test]
    public void FromEffort_UndefinedEffort_Throws() =>
        Assert.Throws<DomainValidationException>(() => WorkoutFeedback.FromEffort("h1", (EffortFeedback)99, PacingFeedback.Right, DifficultyFeedback.Right));

    [Test]
    public void FromEffort_EasyRaisesAndTooHardLowersTheIntensityButRightHolds()
    {
        double IntensityChange(EffortFeedback effort) => Pure.PureAdaptationEngine.Apply(
            AdaptationProfile.Starter,
            WorkoutFeedback.FromEffort("h1", effort, PacingFeedback.Right, DifficultyFeedback.Right),
            WorkoutCompletionStatus.Completed).IntensityChange;

        Assert.That(IntensityChange(EffortFeedback.Easy), Is.GreaterThan(0));
        Assert.That(IntensityChange(EffortFeedback.Right), Is.EqualTo(0));
        Assert.That(IntensityChange(EffortFeedback.TooHard), Is.LessThan(0));
    }
}
