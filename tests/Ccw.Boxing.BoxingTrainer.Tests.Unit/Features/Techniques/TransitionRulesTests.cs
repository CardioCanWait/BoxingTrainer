using Ccw.Boxing.BoxingTrainer.Domain.Techniques;
using Ccw.Boxing.BoxingTrainer.Domain.Workouts;
using NUnit.Framework;

namespace Ccw.Boxing.BoxingTrainer.Tests.Unit.Features.Techniques;

[TestFixture]
public sealed class TransitionRulesTests
{
    private static readonly TechniqueCatalog Catalog = TechniqueCatalog.Default;

    private static TransitionRule? Rule(string from, string to) => TransitionRules.Evaluate(Catalog.Get(from), Catalog.Get(to)).Violation;

    [TestCase("jab", "cross")]
    [TestCase("cross", "lead-hook")]
    [TestCase("lead-hook", "cross")]
    [TestCase("jab", "jab")]
    [TestCase("jab", "lead-uppercut")]
    [TestCase("cross", "rear-low-kick")]
    [TestCase("cross", "switch-kick")]
    [TestCase("jab", "rear-low-kick")]
    [TestCase("lead-hook", "rear-low-kick")]
    [TestCase("rear-low-kick", "lead-hook")]
    [TestCase("rear-low-kick", "step-back")]
    [TestCase("step-back", "lead-teep")]
    [TestCase("lead-teep", "rear-low-kick")]
    [TestCase("lead-low-kick", "rear-low-kick")]
    [TestCase("rear-knee", "lead-elbow")]
    [TestCase("lead-hook", "rear-elbow")]
    [TestCase("cross", "rear-knee")]
    [TestCase("lead-elbow", "slip")]
    [TestCase("slip", "slip")]
    [TestCase("slip", "cross")]
    [TestCase("check-kick", "rear-low-kick")]
    [TestCase("sprawl", "pushup")]
    [TestCase("sprawl", "sprawl")]
    [TestCase("switch-stance", "jab")]
    public void Evaluate_AcceptsRealisticTransitions(string from, string to)
    {
        Assert.That(Rule(from, to), Is.Null);
    }

    [TestCase("sprawl", "jab", TransitionRule.ConditioningIsolation)]
    [TestCase("jab", "burpee", TransitionRule.ConditioningIsolation)]
    [TestCase("step-back", "pushup", TransitionRule.ConditioningIsolation)]
    [TestCase("cross", "cross", TransitionRule.NotRepeatable)]
    [TestCase("pivot", "pivot", TransitionRule.NotRepeatable)]
    [TestCase("switch-stance", "switch-stance", TransitionRule.NotRepeatable)]
    [TestCase("cross", "rear-uppercut", TransitionRule.CommittedSameLimb)]
    [TestCase("lead-hook", "lead-uppercut", TransitionRule.CommittedSameLimb)]
    [TestCase("rear-low-kick", "rear-knee", TransitionRule.CommittedSameLimb)]
    [TestCase("lead-low-kick", "lead-knee", TransitionRule.CommittedSameLimb)]
    [TestCase("rear-low-kick", "lead-teep", TransitionRule.RearToLeadLeg)]
    [TestCase("rear-middle-kick", "lead-knee", TransitionRule.RearToLeadLeg)]
    [TestCase("rear-knee", "switch-kick", TransitionRule.RearToLeadLeg)]
    [TestCase("lead-teep", "lead-knee", TransitionRule.RangeSkip)]
    [TestCase("jab", "rear-knee", TransitionRule.RangeSkip)]
    [TestCase("rear-knee", "jab", TransitionRule.RangeSkip)]
    [TestCase("rear-low-kick", "rear-elbow", TransitionRule.RangeSkip)]
    [TestCase("lead-elbow", "lead-teep", TransitionRule.RangeSkip)]
    public void Evaluate_RejectsViolationsWithTheExpectedRule(string from, string to, TransitionRule expected)
    {
        var verdict = TransitionRules.Evaluate(Catalog.Get(from), Catalog.Get(to));

        Assert.Multiple(() =>
        {
            Assert.That(verdict.IsValid, Is.False);
            Assert.That(verdict.Violation, Is.EqualTo(expected));
        });
    }

    [Test]
    public void Evaluate_PunchesMayCloseRangeFreely()
    {
        var punches = Catalog.InCategory(TechniqueCategory.Punch).Where(p => p.Id is "jab" or "lead-uppercut").ToList();

        Assert.That(TransitionRules.Evaluate(punches[0], punches[1]).IsValid, Is.True);
        Assert.That(TransitionRules.Evaluate(punches[1], punches[0]).IsValid, Is.True);
    }

    [Test]
    public void Evaluate_IsDeterministic()
    {
        foreach (var from in Catalog.All)
        {
            foreach (var to in Catalog.All)
            {
                Assert.That(TransitionRules.Evaluate(from, to), Is.EqualTo(TransitionRules.Evaluate(from, to)));
            }
        }
    }

    [Test]
    public void Evaluate_ConditioningConnectsOnlyWithConditioning()
    {
        foreach (var from in Catalog.All)
        {
            foreach (var to in Catalog.All)
            {
                var bothConditioning = from.Category == TechniqueCategory.Conditioning
                    && to.Category == TechniqueCategory.Conditioning;
                var anyConditioning = from.Category == TechniqueCategory.Conditioning
                    || to.Category == TechniqueCategory.Conditioning;
                if (anyConditioning && !bothConditioning)
                {
                    Assert.That(TransitionRules.Evaluate(from, to).Violation, Is.EqualTo(TransitionRule.ConditioningIsolation), $"{from}->{to}");
                }
            }
        }
    }

    [Test]
    public void Evaluate_NonRepeatableTechniquesNeverFollowThemselves()
    {
        foreach (var technique in Catalog.All)
        {
            var verdict = TransitionRules.Evaluate(technique, technique);
            Assert.That(verdict.IsValid, Is.EqualTo(technique.Repeatable), technique.Id);
        }
    }

    [TestCase("jab", "slip", "cross", true)]
    [TestCase("jab", "parry", "lead-hook", true)]
    [TestCase("lead-hook", "block-high", "cross", true)]
    [TestCase("rear-low-kick", "check-kick", "rear-low-kick", true)]
    [TestCase("rear-middle-kick", "block-body", "cross", true)]
    [TestCase("rear-low-kick", "slip", "cross", false)]
    [TestCase("rear-high-kick", "check-kick", "cross", false)]
    [TestCase("jab", "slip", "slip", false)]
    [TestCase("jab", "slip", "burpee", false)]
    [TestCase("jab", "cross", "lead-hook", false)]
    public void IsValidCounter_RequiresAnsweringDefenceAndStrikeCounter(string incoming, string defense, string counter, bool expected)
    {
        Assert.That(TransitionRules.IsValidCounter(Catalog.Get(incoming), Catalog.Get(defense), Catalog.Get(counter)), Is.EqualTo(expected));
    }

    [Test]
    public void Guards_RejectNull()
    {
        var jab = Catalog.Get("jab");

        Assert.Multiple(() =>
        {
            Assert.Throws<ArgumentNullException>(() => TransitionRules.Evaluate(null!, jab));
            Assert.Throws<ArgumentNullException>(() => TransitionRules.Evaluate(jab, null!));
            Assert.Throws<ArgumentNullException>(() => TransitionRules.IsValidCounter(null!, jab, jab));
            Assert.Throws<ArgumentNullException>(() => TransitionRules.IsValidCounter(jab, null!, jab));
            Assert.Throws<ArgumentNullException>(() => TransitionRules.IsValidCounter(jab, jab, null!));
        });
    }
}
