using Ccw.Boxing.BoxingTrainer.Domain.Recommendations;
using Ccw.Boxing.BoxingTrainer.Domain.Techniques;
using Ccw.Boxing.BoxingTrainer.Domain.Workouts;
using Ccw.Boxing.BoxingTrainer.Primitives.Features.Recommendations;
using NUnit.Framework;

namespace Ccw.Boxing.BoxingTrainer.Tests.Unit.Features.Home;

/// <summary>The conversion of a recommendation spec into a planner request must keep every field of the spec, notably its ruleset.</summary>
[TestFixture]
public sealed class PureRecommendationRequestTests
{
    [Test]
    public void ToRequest_KeepsTheNonDefaultRulesetAndTheOtherSpecFields()
    {
        var ruleset = SportRuleset.All.First(r => r.Sport == CombatSport.Kickboxing && r != SportRuleset.DefaultFor(CombatSport.Kickboxing));
        var spec = new WorkoutRecommendationSpec(
            CombatSport.Kickboxing, ruleset.Id, WorkoutObjective.Power, SkillLevel.Intermediate, TrainingMode.Shadowboxing, 6, 5, 100, 5,
            TimeSpan.FromMinutes(3), TimeSpan.FromSeconds(45), ["jab"]);

        var request = PureRecommendationRequest.ToRequest(spec, 9);

        Assert.That(request.RulesetId, Is.EqualTo(ruleset.Id));
        Assert.That(request.TrainingMode, Is.EqualTo(TrainingMode.Shadowboxing));
        Assert.That(request.RoundCount, Is.EqualTo(5));
        Assert.That(request.Emphasis.IsAllowed("jab"), Is.False);
    }
}
