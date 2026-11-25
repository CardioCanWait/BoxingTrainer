using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Recommendations;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Recommendations;

[TestFixture]
public sealed class PureStarterWorkoutTests
{
    private static IEnumerable<TestCaseData> SportsAndModes() =>
        from sport in Enum.GetValues<CombatSport>()
        from mode in Enum.GetValues<TrainingMode>()
        select new TestCaseData(sport, mode);

    [TestCaseSource(nameof(SportsAndModes))]
    public void Create_ForEverySportAndMode_IsAGentleBeginnerPlanWithLegalBeginnerTechniques(CombatSport sport, TrainingMode mode)
    {
        var plan = PureStarterWorkout.Create(sport, mode)!;
        var ruleset = SportRuleset.DefaultFor(sport);

        Assert.That(plan.Sport, Is.EqualTo(sport));
        Assert.That(plan.TrainingMode, Is.EqualTo(mode));
        Assert.That(plan.RulesetId, Is.EqualTo(ruleset.Id));
        Assert.That(plan.SkillLevel, Is.EqualTo(SkillLevel.Beginner));
        Assert.That(plan.Intensity, Is.LessThanOrEqualTo(4));
        Assert.That(plan.Rounds, Has.Length.EqualTo(3));
        Assert.That(plan.TotalDuration, Is.InRange(TimeSpan.FromMinutes(7), TimeSpan.FromMinutes(12)));
        var calls = plan.Rounds.SelectMany(r => r.Drills).SelectMany(d => d.Techniques).ToList();
        Assert.That(calls, Is.Not.Empty);
        foreach (var call in calls)
        {
            var definition = TechniqueCatalog.Default.Get(call.TechniqueId);
            Assert.That(ruleset.IsLegal(definition), Is.True, call.TechniqueId);
            Assert.That(definition.MinimumSkill, Is.EqualTo(SkillLevel.Beginner), call.TechniqueId);
        }
    }

    [Test]
    public void Create_Boxing_HasPunchesAndNoKicks()
    {
        var categories = PureStarterWorkout.Create(CombatSport.Boxing, TrainingMode.HeavyBag)!
            .Rounds.SelectMany(r => r.Drills).SelectMany(d => d.Techniques).Select(t => t.Category).Distinct().ToList();

        Assert.That(categories, Does.Contain(TechniqueCategory.Punch));
        Assert.That(categories, Does.Not.Contain(TechniqueCategory.Kick));
    }

    [Test]
    public void Create_Kickboxing_IncludesAKick() =>
        Assert.That(
            PureStarterWorkout.Create(CombatSport.Kickboxing, TrainingMode.HeavyBag)!.Rounds.SelectMany(r => r.Drills).SelectMany(d => d.Techniques).Select(t => t.Category),
            Does.Contain(TechniqueCategory.Kick));

    [Test]
    public void Create_RespectsExcludedTechniques()
    {
        var calls = PureStarterWorkout.Create(CombatSport.Boxing, TrainingMode.HeavyBag, ["jab", "slip"])!
            .Rounds.SelectMany(r => r.Drills).SelectMany(d => d.Techniques).Select(t => t.TechniqueId).ToList();

        Assert.That(calls, Does.Not.Contain("jab"));
        Assert.That(calls, Does.Not.Contain("slip"));
        Assert.That(calls, Is.Not.Empty);
    }

    [Test]
    public void Create_ExcludingEveryStrike_ReturnsNull()
    {
        var strikes = SportRuleset.Boxing.LegalTechniques(TechniqueCatalog.Default).Where(t => t.IsStrike).Select(t => t.Id);

        Assert.That(PureStarterWorkout.Create(CombatSport.Boxing, TrainingMode.HeavyBag, strikes), Is.Null);
    }

    [TestCaseSource(nameof(SportsAndModes))]
    public void Create_IsACalledWorkoutWithAFinisherInEveryRound(CombatSport sport, TrainingMode mode)
    {
        var plan = PureStarterWorkout.Create(sport, mode)!;

        Assert.That(plan.Rounds.SelectMany(r => r.Drills).Select(d => d.ExecutionMode), Has.All.EqualTo(DrillExecutionMode.CalledCombination));
        Assert.That(plan.Rounds.Select(r => r.Drills[^1].IsFinisher), Has.All.True);
    }

    [Test]
    public void Create_IsDeterministic() =>
        Assert.That(PureStarterWorkout.Create(CombatSport.MuayThai, TrainingMode.Shadowboxing), Is.EqualTo(PureStarterWorkout.Create(CombatSport.MuayThai, TrainingMode.Shadowboxing)));
}
