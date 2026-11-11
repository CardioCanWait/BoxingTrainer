using Ccw.Boxing.BoxingTrainer.Domain.Adaptation;
using Ccw.Boxing.BoxingTrainer.Domain.Workouts;
using NUnit.Framework;

namespace Ccw.Boxing.BoxingTrainer.Tests.Unit.Features.Adaptation;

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
}
