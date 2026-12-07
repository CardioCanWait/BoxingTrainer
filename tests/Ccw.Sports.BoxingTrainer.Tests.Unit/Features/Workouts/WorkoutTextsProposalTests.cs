using System.Globalization;
using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Maui;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Catalog;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;
using NUnit.Framework;
using static Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Workouts.WorkoutPlanFixtures;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Workouts;

/// <summary>Checks proposal hero and compact card copy for curated workouts and template plans, including sport-aware summaries.</summary>
[TestFixture]
public sealed class WorkoutTextsProposalTests
{
    private readonly WorkoutTexts _texts = new();

    [SetUp]
    public void SetUp() => AppResources.Culture = CultureInfo.GetCultureInfo("en");

    [TearDown]
    public void TearDown() => AppResources.Culture = null;

    [Test]
    public void CuratedProposalCardsUseLocalizedObjectiveCopyAndNameTheSportForEveryObjective()
    {
        foreach (var objective in Enum.GetValues<WorkoutObjective>())
        {
            var plan = Plan(objective, CombatSport.MuayThai);
            var compact = _texts.CreateProposalCard(plan, 2);
            var hero = _texts.CreateProposalHeroCard(plan);

            Assert.That(compact.Title, Is.EqualTo(ExpectedTitle(objective)), objective.ToString());
            Assert.That(compact.Description, Is.EqualTo(ExpectedDescription(objective)), objective.ToString());
            Assert.That(compact.Summary, Is.EqualTo(_texts.SportSummary(plan)), objective.ToString());
            Assert.That(compact.Summary, Does.StartWith(AppResources.SportMuayThai), objective.ToString());
            Assert.That(compact.Image, Is.EqualTo(ExpectedImage(objective)), objective.ToString());
            Assert.That(compact.Plan, Is.SameAs(plan), objective.ToString());
            Assert.That(compact.Position, Is.EqualTo(2), objective.ToString());
            Assert.That(hero.Title, Is.EqualTo(ExpectedTitle(objective)), objective.ToString());
            Assert.That(hero.Subtitle, Is.EqualTo(_texts.SportSummary(plan)), objective.ToString());
            Assert.That(hero.Subtitle, Does.StartWith(AppResources.SportMuayThai), objective.ToString());
            Assert.That(hero.Plan, Is.SameAs(plan), objective.ToString());
        }
    }

    [Test]
    public void TemplateProposalCardsUseLocalizedTemplateCopyAndNameTheSport()
    {
        var plan = Plan(WorkoutObjective.Power, CombatSport.MuayThai, "power-rounds");

        var compact = _texts.CreateProposalCard(plan, 0);
        var hero = _texts.CreateProposalHeroCard(plan);

        Assert.That(compact.Title, Is.EqualTo(AppResources.TemplatePowerRoundsName));
        Assert.That(compact.Description, Is.EqualTo(AppResources.TemplatePowerRoundsDescription));
        Assert.That(compact.Summary, Is.EqualTo(_texts.SportSummary(plan)));
        Assert.That(compact.Summary, Does.StartWith(AppResources.SportMuayThai));
        Assert.That(compact.Plan, Is.SameAs(plan));
        Assert.That(hero.Title, Is.EqualTo(AppResources.TemplatePowerRoundsName));
        Assert.That(hero.Subtitle, Is.EqualTo(_texts.SportSummary(plan)));
        Assert.That(hero.Subtitle, Does.StartWith(AppResources.SportMuayThai));
        Assert.That(hero.Plan, Is.SameAs(plan));
    }

    [Test]
    public void EveryBuiltInTemplateHasLocalizedCompactAndHeroProposalCopy()
    {
        foreach (var template in PureWorkoutTemplateCatalog.All)
        {
            var plan = Plan(template.Objective, CombatSport.MuayThai, template.Id);
            var compact = _texts.CreateProposalCard(plan, 0);
            var hero = _texts.CreateProposalHeroCard(plan);

            Assert.That(compact.Title, Is.Not.Empty, template.Id);
            Assert.That(compact.Description, Is.Not.Empty, template.Id);
            Assert.That(compact.Summary, Does.StartWith(AppResources.SportMuayThai), template.Id);
            Assert.That(hero.Title, Is.EqualTo(compact.Title), template.Id);
            Assert.That(hero.Subtitle, Does.StartWith(AppResources.SportMuayThai), template.Id);
            Assert.That(compact.Plan, Is.SameAs(plan), template.Id);
            Assert.That(hero.Plan, Is.SameAs(plan), template.Id);
        }
    }

    private static WorkoutPlan Plan(WorkoutObjective objective, CombatSport sport, string? templateId = null)
    {
        var source = Workout();
        var rulesetId = SportRuleset.All.Single(ruleset => ruleset.Sport == sport).Id;
        return new WorkoutPlan(source.Id, sport, rulesetId, objective,
            source.SkillLevel, source.TrainingMode, source.Intensity, source.Rounds, templateId: templateId);
    }

    private static string ExpectedTitle(WorkoutObjective objective) => objective switch
    {
        WorkoutObjective.HighIntensityConditioning => AppResources.ObjectiveHighIntensity,
        WorkoutObjective.AerobicConditioning => AppResources.ObjectiveAerobic,
        WorkoutObjective.Technique => AppResources.ObjectiveTechnique,
        WorkoutObjective.Coordination => AppResources.ObjectiveCoordination,
        WorkoutObjective.SpeedAndExplosiveness => AppResources.ObjectiveSpeed,
        WorkoutObjective.Power => AppResources.ObjectivePower,
        WorkoutObjective.FightOriented => AppResources.ObjectiveFight,
        WorkoutObjective.MixedConditioning => AppResources.ObjectiveMixed,
        _ => throw new ArgumentOutOfRangeException(nameof(objective), objective, null),
    };

    private static string ExpectedDescription(WorkoutObjective objective) => objective switch
    {
        WorkoutObjective.Technique => AppResources.HomeGoalTechniqueDescription,
        WorkoutObjective.Coordination => AppResources.HomeGoalCoordinationDescription,
        WorkoutObjective.HighIntensityConditioning => AppResources.HomeGoalHighIntensityDescription,
        WorkoutObjective.AerobicConditioning => AppResources.HomeGoalOxygenDescription,
        WorkoutObjective.Power => AppResources.TemplatePowerRoundsDescription,
        WorkoutObjective.FightOriented => AppResources.TemplateFightSimulationDescription,
        WorkoutObjective.SpeedAndExplosiveness or WorkoutObjective.MixedConditioning => string.Empty,
        _ => throw new ArgumentOutOfRangeException(nameof(objective), objective, null),
    };

    private static string ExpectedImage(WorkoutObjective objective) => objective switch
    {
        WorkoutObjective.Technique => "goal_technique.jpg",
        WorkoutObjective.Coordination => "goal_coordination.jpg",
        WorkoutObjective.SpeedAndExplosiveness or WorkoutObjective.Power or WorkoutObjective.HighIntensityConditioning => "goal_high_intensity.jpg",
        WorkoutObjective.AerobicConditioning or WorkoutObjective.MixedConditioning => "goal_oxygen.jpg",
        WorkoutObjective.FightOriented => "boxing_hero.jpg",
        _ => throw new ArgumentOutOfRangeException(nameof(objective), objective, null),
    };
}
