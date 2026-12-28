using System.Globalization;
using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Maui;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Catalog;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Home;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;
using NUnit.Framework;
using static Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Workouts.WorkoutPlanFixtures;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Workouts;

/// <summary>Checks proposal hero and compact card copy for curated workouts and template plans, including sport-aware summaries.</summary>
[TestFixture]
public sealed class WorkoutTextsProposalTests
{
    [Test]
    public void HomeCardImageSet_IsUniqueAndStableForDate_AndChangesAcrossDates()
    {
        var date = new DateOnly(2026, 12, 20);
        var pool = WorkoutTexts.HomeCardImageSet(date, 8);
        var first = WorkoutTexts.HomeCardImageSet(date, 5);
        var sameDay = WorkoutTexts.HomeCardImageSet(date, 5);
        var nextDay = WorkoutTexts.HomeCardImageSet(date.AddDays(1), 5);

        Assert.That(pool, Is.EquivalentTo(new[]
        {
            "home_goal_technique.jpg", "home_goal_high_intensity.jpg", "home_goal_oxygen.jpg", "home_goal_coordination.jpg",
            "home_athlete_young_black_male.jpg", "home_athlete_older_white_male.jpg", "home_athlete_black_female_long_guard.jpg", "home_athlete_white_female.jpg",
        }));
        Assert.That(first, Has.Length.EqualTo(5));
        Assert.That(first.Distinct().Count(), Is.EqualTo(5));
        Assert.That(sameDay, Is.EqualTo(first));
        Assert.That(nextDay, Is.Not.EqualTo(first));
        Assert.That(first, Is.All.Matches<string>(image => image.EndsWith(".jpg", StringComparison.Ordinal)));
    }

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
    public void FocusProposalCardsUseSharedFocusCopyAndNameTheSport()
    {
        var plan = Plan(WorkoutObjective.SpeedAndPower, CombatSport.MuayThai, "power-rounds");

        var compact = _texts.CreateProposalCard(plan, 0);
        var hero = _texts.CreateProposalHeroCard(plan);

        Assert.That(compact.Title, Is.EqualTo(AppResources.ObjectiveSpeed));
        Assert.That(compact.Description, Is.EqualTo(AppResources.FocusSpeedAndPowerDescription));
        Assert.That(compact.Summary, Is.EqualTo(_texts.SportSummary(plan)));
        Assert.That(compact.Summary, Does.StartWith(AppResources.SportMuayThai));
        Assert.That(compact.Plan, Is.SameAs(plan));
        Assert.That(hero.Title, Is.EqualTo(AppResources.ObjectiveSpeed));
        Assert.That(hero.Subtitle, Is.EqualTo(_texts.SportSummary(plan)));
        Assert.That(hero.Subtitle, Does.StartWith(AppResources.SportMuayThai));
        Assert.That(hero.Plan, Is.SameAs(plan));
    }

    [Test]
    public void AuthoredFourLevelOverloadUsesItsLocalizedWorkoutTitle()
    {
        var source = Plan(WorkoutObjective.Technique, CombatSport.Boxing);
        var plan = new WorkoutPlan("kickboxing-four-level-overload", CombatSport.Kickboxing, "k-1", source.Objective,
            source.SkillLevel, source.TrainingMode, source.Intensity, source.Rounds);

        Assert.That(_texts.AuthoredWorkoutName(plan), Is.EqualTo(AppResources.WorkoutNameFourLevelOverload));
    }

    [Test]
    public void EveryFocusHasLocalizedCompactAndHeroProposalCopy()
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
        WorkoutObjective.HighIntensityIntervalTraining => AppResources.ObjectiveHighIntensity,
        WorkoutObjective.AerobicConditioning => AppResources.ObjectiveAerobic,
        WorkoutObjective.Technique => AppResources.ObjectiveTechnique,
        WorkoutObjective.SpeedAndPower => AppResources.ObjectiveSpeed,
        _ => throw new ArgumentOutOfRangeException(nameof(objective), objective, null),
    };

    private static string ExpectedDescription(WorkoutObjective objective) => objective switch
    {
        WorkoutObjective.Technique => AppResources.FocusTechniqueDescription,
        WorkoutObjective.HighIntensityIntervalTraining => AppResources.FocusHighIntensityDescription,
        WorkoutObjective.AerobicConditioning => AppResources.FocusAerobicDescription,
        WorkoutObjective.SpeedAndPower => AppResources.FocusSpeedAndPowerDescription,
        _ => throw new ArgumentOutOfRangeException(nameof(objective), objective, null),
    };

    private static string ExpectedImage(WorkoutObjective objective) => objective switch
    {
        WorkoutObjective.Technique => "goal_technique.jpg",
        WorkoutObjective.SpeedAndPower or WorkoutObjective.HighIntensityIntervalTraining => "goal_high_intensity.jpg",
        WorkoutObjective.AerobicConditioning => "goal_oxygen.jpg",
        _ => throw new ArgumentOutOfRangeException(nameof(objective), objective, null),
    };
}
