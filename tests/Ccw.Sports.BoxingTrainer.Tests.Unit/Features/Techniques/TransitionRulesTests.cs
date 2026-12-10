using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Techniques;

[TestFixture]
public sealed class TransitionRulesTests
{
    private static readonly TechniqueCatalog Catalog = TechniqueCatalog.Default;

    private static TransitionRule? Rule(string from, string to) => TransitionRules.Evaluate(Catalog.Get(from), Catalog.Get(to)).Violation;

    [TestCase("jab", "cross")]
    [TestCase("cross", "rear-uppercut")]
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

    // Independently written expectations: explicit id groups, not derived from the production rule code.
    private static readonly string[] CommittedRearHand = ["cross", "rear-hook", "rear-uppercut", "body-cross", "rear-body-hook", "rear-elbow", "downward-elbow"];
    private static readonly string[] CommittedLeadHand = ["lead-hook", "lead-uppercut", "lead-body-hook", "lead-elbow"];
    private static readonly string[] CommittedRearLeg = ["rear-teep", "rear-low-kick", "rear-middle-kick", "rear-high-kick", "rear-knee"];
    private static readonly string[] CommittedLeadLeg = ["lead-low-kick", "lead-middle-kick", "lead-high-kick", "switch-kick", "lead-knee"];
    private static readonly string[] LeadLegAny = [.. CommittedLeadLeg, "lead-teep"];
    private static readonly string[] LongNonPunch = ["lead-teep", "rear-teep", "lead-low-kick", "rear-low-kick", "lead-middle-kick", "rear-middle-kick", "lead-high-kick", "rear-high-kick", "switch-kick"];
    private static readonly string[] CloseNonPunch = ["lead-knee", "rear-knee", "lead-elbow", "rear-elbow", "downward-elbow"];
    private static readonly string[] LongPunch = ["jab", "body-jab"];
    private static readonly string[] ClosePunch = ["lead-uppercut", "rear-uppercut"];

    [Test]
    public void DistinctCommittedStrikesOnTheSameLimb_AreNotRejectedByThatRule()
    {
        foreach (var group in new[] { CommittedRearHand, CommittedLeadHand, CommittedRearLeg, CommittedLeadLeg })
        {
            foreach (var from in group)
            {
                foreach (var to in group)
                {
                    var violation = Rule(from, to);
                    if (from == to)
                    {
                        Assert.That(violation, Is.EqualTo(TransitionRule.NotRepeatable), $"{from}->{to}");
                    }
                    else
                    {
                        Assert.That(violation, Is.Not.EqualTo(TransitionRule.CommittedSameLimb), $"{from}->{to}");
                    }
                }
            }
        }
    }

    [TestCase("lead-uppercut", "rear-high-kick")]
    [TestCase("lead-uppercut", "lead-high-kick")]
    [TestCase("rear-uppercut", "rear-high-kick")]
    public void UppercutToHighKick_IsAllowedAcrossTheRangeGap(string from, string to) =>
        Assert.That(Rule(from, to), Is.Null);

    [Test]
    public void RearToLeadLeg_HoldsForEveryCommittedRearLegThenAnyLeadLegTechnique()
    {
        foreach (var from in CommittedRearLeg)
        {
            foreach (var to in LeadLegAny)
            {
                Assert.That(Rule(from, to), Is.EqualTo(TransitionRule.RearToLeadLeg), $"{from}->{to}");
            }
        }
    }

    [Test]
    public void LeadLegToRearLeg_IsNotRestrictedByTheWeightRule()
    {
        foreach (var from in LeadLegAny)
        {
            foreach (var to in CommittedRearLeg)
            {
                Assert.That(Rule(from, to), Is.Not.EqualTo(TransitionRule.RearToLeadLeg), $"{from}->{to}");
            }
        }
    }

    [Test]
    public void RangeSkip_HoldsForEveryLongToCloseStrikePairInvolvingANonPunch()
    {
        var earlierRuleApplies = (string a, string b) =>
            new[] { CommittedRearHand, CommittedLeadHand, CommittedRearLeg, CommittedLeadLeg }.Any(g => g.Contains(a) && g.Contains(b))
            || (CommittedRearLeg.Contains(a) && LeadLegAny.Contains(b));

        var pairs = new List<(string, string)>();
        foreach (var l in LongNonPunch.Concat(LongPunch))
        {
            foreach (var c in CloseNonPunch.Concat(ClosePunch))
            {
                if (LongPunch.Contains(l) && ClosePunch.Contains(c))
                {
                    continue;
                }

                pairs.Add((l, c));
                pairs.Add((c, l));
            }
        }

        foreach (var (from, to) in pairs)
        {
            var uppercutToHighKick = (from is "lead-uppercut" or "rear-uppercut")
                && (to is "lead-high-kick" or "rear-high-kick");
            if (uppercutToHighKick)
            {
                Assert.That(Rule(from, to), Is.Null, $"{from}->{to}");
                continue;
            }

            var violation = Rule(from, to);
            Assert.That(violation, Is.Not.Null, $"{from}->{to}");
            if (!earlierRuleApplies(from, to))
            {
                Assert.That(violation, Is.EqualTo(TransitionRule.RangeSkip), $"{from}->{to}");
            }
        }
    }

    [Test]
    public void RangeSkip_NeverAppliesToPunchPairsOrToNonStrikes()
    {
        foreach (var l in LongPunch)
        {
            foreach (var c in ClosePunch)
            {
                Assert.That(Rule(l, c), Is.Null, $"{l}->{c}");
                Assert.That(Rule(c, l), Is.Null, $"{c}->{l}");
            }
        }

        foreach (var neutral in new[] { "slip", "block-body", "step-back", "pivot" })
        {
            foreach (var strike in LongNonPunch.Concat(CloseNonPunch))
            {
                Assert.That(Rule(neutral, strike), Is.Null, $"{neutral}->{strike}");
                Assert.That(Rule(strike, neutral), Is.Null, $"{strike}->{neutral}");
            }
        }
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
