using Ccw.Boxing.BoxingTrainer.Domain.Techniques;
using Ccw.Boxing.BoxingTrainer.Domain.Workouts;
using NUnit.Framework;

namespace Ccw.Boxing.BoxingTrainer.Tests.Unit.Features.Techniques;

[TestFixture]
public sealed class SequenceValidatorTests
{
    private static readonly TechniqueCatalog Catalog = TechniqueCatalog.Default;

    private static SequenceValidator Validator(SportRuleset ruleset) => new(TransitionMatrix.Create(Catalog, ruleset));

    [TestCase("jab,cross,lead-hook")]
    [TestCase("jab,cross,rear-low-kick")]
    [TestCase("jab,cross,switch-kick")]
    [TestCase("jab,cross,lead-hook,slip,cross")]
    [TestCase("jab,cross,lead-hook,rear-low-kick,step-back,lead-teep")]
    [TestCase("jab,cross,lead-hook,rear-elbow,slip,cross,rear-knee")]
    public void Validate_AcceptsRealisticMuayThaiCombinations(string sequence)
    {
        var result = Validator(SportRuleset.MuayThai).Validate(sequence.Split(','), Catalog);

        Assert.That(result.IsValid, Is.True, string.Join(";", result.Issues));
    }

    [Test]
    public void Validate_EmptySequenceIsValid()
    {
        var result = Validator(SportRuleset.Boxing).Validate([], Catalog);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsValid, Is.True);
            Assert.That(result.FinalOrientation, Is.EqualTo(StanceOrientation.Original));
        });
    }

    [Test]
    public void Validate_ReportsEveryIssueWithPositionAndKind()
    {
        var result = Validator(SportRuleset.Boxing).Validate(["jab", "cross", "cross", "rear-low-kick", "flying-armbar", "sprawl"], Catalog);

        Assert.That(result.Issues, Is.EqualTo(new[]
        {
            new SequenceIssue(2, "cross", SequenceIssueKind.InvalidTransition, TransitionRule.NotRepeatable),
            new SequenceIssue(3, "rear-low-kick", SequenceIssueKind.NotAvailable),
            new SequenceIssue(4, "flying-armbar", SequenceIssueKind.UnknownTechnique),
        }));
    }

    [Test]
    public void Validate_TechniqueAfterAnUnavailableOneIsNotJudgedAgainstIt()
    {
        var result = Validator(SportRuleset.Boxing).Validate(["rear-low-kick", "jab"], Catalog);

        Assert.That(result.Issues, Is.EqualTo(new[] { new SequenceIssue(0, "rear-low-kick", SequenceIssueKind.NotAvailable) }));
    }

    [Test]
    public void Validate_ConditioningCannotBeMixedWithStrikes()
    {
        var result = Validator(SportRuleset.Boxing).Validate(["jab", "burpee", "sprawl"], Catalog);

        Assert.That(result.Issues, Is.EqualTo(new[] { new SequenceIssue(1, "burpee", SequenceIssueKind.InvalidTransition, TransitionRule.ConditioningIsolation) }));
    }

    [Test]
    public void Validate_SwitchKickKeepsTheStanceButSwitchStanceFlipsIt()
    {
        var validator = Validator(SportRuleset.KickboxingK1);

        Assert.Multiple(() =>
        {
            Assert.That(validator.Validate(["jab", "cross", "switch-kick"], Catalog).FinalOrientation, Is.EqualTo(StanceOrientation.Original));
            Assert.That(validator.Validate(["jab", "switch-stance", "cross"], Catalog).FinalOrientation, Is.EqualTo(StanceOrientation.Switched));
            Assert.That(validator.Validate(["switch-stance", "step-back", "switch-stance"], Catalog).FinalOrientation, Is.EqualTo(StanceOrientation.Original));
        });
    }

    [Test]
    public void Validate_RespectsTheMatrixSkillLevel()
    {
        var validator = new SequenceValidator(TransitionMatrix.Create(Catalog, SportRuleset.Boxing, SkillLevel.Beginner));

        var result = validator.Validate(["jab", "rear-hook"], Catalog);

        Assert.That(result.Issues, Is.EqualTo(new[] { new SequenceIssue(1, "rear-hook", SequenceIssueKind.NotAvailable) }));
    }

    [Test]
    public void Validate_NullInput_Throws()
    {
        var validator = Validator(SportRuleset.Boxing);

        Assert.Multiple(() =>
        {
            Assert.Throws<ArgumentNullException>(() => validator.Validate(null!, Catalog));
            Assert.Throws<ArgumentNullException>(() => validator.Validate(["jab"], null!));
            Assert.Throws<ArgumentNullException>(() => new SequenceValidator(null!));
        });
    }
}
