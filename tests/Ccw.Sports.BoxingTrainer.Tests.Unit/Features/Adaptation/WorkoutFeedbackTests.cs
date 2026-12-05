using Ccw.Sports.BoxingTrainer.Domain.Adaptation;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Adaptation;

[TestFixture]
public sealed class WorkoutFeedbackTests
{
    [Test]
    public void Constructor_TrimsTheHistoryEntryId() =>
        Assert.That(new WorkoutFeedback(" h1 ", PacingFeedback.Right, DifficultyFeedback.Right).HistoryEntryId, Is.EqualTo("h1"));

    [TestCase("")]
    [TestCase("  ")]
    public void Constructor_BlankHistoryEntryId_Throws(string id) =>
        Assert.Throws<DomainValidationException>(() => new WorkoutFeedback(id, PacingFeedback.Right, DifficultyFeedback.Right));

    [Test]
    public void Constructor_UndefinedAnswers_Throw()
    {
        Assert.Throws<DomainValidationException>(() => new WorkoutFeedback("h", (PacingFeedback)99, DifficultyFeedback.Right));
        Assert.Throws<DomainValidationException>(() => new WorkoutFeedback("h", PacingFeedback.Right, (DifficultyFeedback)99));
    }
}
