using Ccw.Sports.BoxingTrainer.Domain.Adaptation;
using Ccw.Sports.BoxingTrainer.Application.Features.Adaptation.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Catalog.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Catalog.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Catalog.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.CuratedCatalog.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Customization.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Customization.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.History.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Home.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Home.Services;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Home;
using Ccw.Sports.BoxingTrainer.Application.Features.Planning.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Recommendations.Services;
using Ccw.Sports.BoxingTrainer.Domain.Planning;
using Ccw.Sports.BoxingTrainer.Domain.Recommendations;
using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Domain.Validation;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Customization;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Adaptation;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.CuratedCatalog;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Recommendations;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.UserData;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Support;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Home;

/// <summary>The presentation-facing services must turn recommendations, templates and customization choices into plans that start immediately, offline.</summary>
[TestFixture]
public sealed class HomeServiceTests
{
    private InMemoryUserPreferencesPort _preferences = null!;
    private InMemoryWorkoutHistoryPort _history = null!;
    private InMemoryTrainingProfilePort _profile = null!;
    private MutableClock _time = null!;
    private HomeService _home = null!;
    private WorkoutCatalogService _catalog = null!;
    private CustomWorkoutService _custom = null!;

    [SetUp]
    public void SetUp()
    {
        _preferences = new InMemoryUserPreferencesPort();
        _history = new InMemoryWorkoutHistoryPort();
        _profile = new InMemoryTrainingProfilePort();
        _time = new MutableClock(new DateTimeOffset(2026, 11, 13, 9, 0, 0, TimeSpan.Zero));
        var prefs = new UserPreferencesService(_preferences);
        var adaptation = new FeedbackAdaptationService(_profile, _history);
        var planning = new WorkoutPlanningService(new WorkoutPlanner(), new WorkoutValidator());
        var recommendations = new RecommendationService(
            prefs,
            new WorkoutHistoryService(_history),
            new CuratedCatalogService(new FakeCatalogSource { Online = false }, new InMemoryCuratedCache()));
        _custom = new CustomWorkoutService(prefs, planning, _time, adaptation);
        _home = new HomeService(recommendations, planning, _time, _custom, adaptation);
        _catalog = new WorkoutCatalogService(prefs, planning, _time, adaptation);
    }

    [Test]
    public async Task RecommendedStart_NewUser_IsTheStarterPlan()
    {
        var start = await _home.Handle(new GetRecommendedStartQuery());

        Assert.That(start.Recommendation.Source, Is.EqualTo(RecommendationSource.Starter));
        Assert.That(start.Plan, Is.SameAs(start.Recommendation.Plan));
    }

    [Test]
    public async Task RecommendedStart_ExperiencedUser_IsPlannedFromTheSpecWithItsRestAndIsStableWithinADay()
    {
        await _history.AppendAsync(RecommendationFixtures.Entry("a", 1, WorkoutObjective.Technique));

        var first = await _home.Handle(new GetRecommendedStartQuery());
        _time.Advance(TimeSpan.FromHours(5));
        var sameDay = await _home.Handle(new GetRecommendedStartQuery());
        _time.Advance(TimeSpan.FromDays(1));
        var nextDay = await _home.Handle(new GetRecommendedStartQuery());

        Assert.That(first.Recommendation.Source, Is.EqualTo(RecommendationSource.NeedsGeneration));
        Assert.That(first.Plan.Objective, Is.EqualTo(first.Recommendation.Spec.Objective));
        Assert.That(first.Plan.Rounds, Has.Length.EqualTo(first.Recommendation.Spec.RoundCount));
        Assert.That(first.Plan.Rounds[0].RestAfter, Is.EqualTo(first.Recommendation.Spec.RestDuration));
        Assert.That(sameDay.Plan, Is.EqualTo(first.Plan));
        Assert.That(nextDay.Plan.Id, Is.Not.EqualTo(first.Plan.Id));
    }

    [TestCase(1, "-longer")]
    [TestCase(-1, "-shorter")]
    public async Task TheCombinationLengthSetting_ShapesRecommendedTemplateAndCustomWorkouts(int step, string suffix)
    {
        await _history.AppendAsync(RecommendationFixtures.Entry("a", 1, WorkoutObjective.Technique));
        _profile.Stored = new AdaptationProfile(100, step);

        var recommended = await _home.Handle(new GetRecommendedStartQuery());
        var template = await _catalog.Handle(new PlanTemplateWorkoutQuery("power-rounds"));
        var custom = await _custom.Handle(new PlanCustomWorkoutQuery(await _custom.Handle(new GetCustomWorkoutDefaultsQuery())));

        Assert.That(new[] { recommended.Plan.Id, template.Id, custom.Id }, Has.All.Contain(suffix));
    }

    [Test]
    public async Task PlanTemplate_UsesTheSportAndEquipmentModeFromPreferences()
    {
        _preferences.Stored = new UserPreferences([CombatSport.MuayThai], TrainingMode.Shadowboxing);

        var plan = await _catalog.Handle(new PlanTemplateWorkoutQuery("power-rounds"));

        Assert.That(plan.Sport, Is.EqualTo(CombatSport.MuayThai));
        Assert.That(plan.TrainingMode, Is.EqualTo(TrainingMode.Shadowboxing));
        Assert.That(plan.Objective, Is.EqualTo(WorkoutObjective.Power));
    }

    [Test]
    public async Task SeveralSports_HomeTakesThemInTurn()
    {
        _preferences.Stored = new UserPreferences([CombatSport.Boxing, CombatSport.MuayThai], TrainingMode.HeavyBag);

        var start = await _home.Handle(new GetRecommendedStartQuery());
        var goals = await _home.Handle(new GetGoalWorkoutsQuery());

        Assert.That(start.Plan.Sport, Is.EqualTo(CombatSport.Boxing));
        Assert.That(goals.Select(g => g.Plan.Sport),
            Is.EqualTo(new[] { CombatSport.MuayThai, CombatSport.Boxing, CombatSport.MuayThai, CombatSport.Boxing }));
        foreach (var plan in goals.Select(g => g.Plan).Prepend(start.Plan))
        {
            var ruleset = SportRuleset.Find(plan.Sport, plan.RulesetId)!;
            var called = plan.Rounds.SelectMany(r => r.Drills).SelectMany(d => d.Techniques).Select(c => c.TechniqueId).Distinct();
            Assert.That(called.Where(id => !ruleset.IsLegal(TechniqueCatalog.Default.Get(id))), Is.Empty, plan.Id);
        }
    }

    [Test]
    public async Task PlanTemplate_UsesTheSportPickedForTemplates()
    {
        _preferences.Stored = new UserPreferences([CombatSport.Boxing, CombatSport.MuayThai], TrainingMode.HeavyBag);

        await _catalog.Handle(new SelectTemplateSportCommand(CombatSport.MuayThai));
        var sports = await _catalog.Handle(new GetTemplateSportsQuery());
        var plan = await _catalog.Handle(new PlanTemplateWorkoutQuery("power-rounds"));

        Assert.That(sports.Sports, Is.EqualTo(new[] { CombatSport.Boxing, CombatSport.MuayThai }));
        Assert.That(sports.Selected, Is.EqualTo(CombatSport.MuayThai));
        Assert.That(plan.Sport, Is.EqualTo(CombatSport.MuayThai));
        Assert.That(plan.Id, Does.Contain("muaythai"));
    }

    [Test]
    public async Task PlanTemplate_DailyOverrideSetsSportAndSeedWithoutChangingSavedTemplateSport()
    {
        _preferences.Stored = new UserPreferences([CombatSport.Boxing, CombatSport.MuayThai], TrainingMode.HeavyBag, templateSport: CombatSport.Boxing);

        var plan = await _catalog.Handle(new PlanTemplateWorkoutQuery("power-rounds", CombatSport.MuayThai, 12345));

        Assert.That(plan.Sport, Is.EqualTo(CombatSport.MuayThai));
        Assert.That(plan.TemplateId, Is.EqualTo("power-rounds"));
        Assert.That(plan.RandomSeed, Is.EqualTo(12345));
        Assert.That(_preferences.Stored!.TemplateSport, Is.EqualTo(CombatSport.Boxing));
    }

    [Test]
    public void PlanTemplate_RejectsDailySportOutsideUserPreferences() =>
        Assert.ThrowsAsync<ArgumentException>(() => _catalog.Handle(new PlanTemplateWorkoutQuery("power-rounds", CombatSport.Kickboxing, 12345)));

    [Test]
    public void SelectTemplateSport_NotChosen_Throws() =>
        Assert.ThrowsAsync<ArgumentException>(() => _catalog.Handle(new SelectTemplateSportCommand(CombatSport.Kickboxing)));

    [Test]
    public void PlanTemplate_UnknownId_Throws() =>
        Assert.ThrowsAsync<ArgumentException>(() => _catalog.Handle(new PlanTemplateWorkoutQuery("nope")));

    [Test]
    public void Catalog_GroupsEveryTemplateExactlyOnce()
    {
        var groups = _catalog.Handle(new GetTemplateCatalogQuery());

        Assert.That(groups.SelectMany(g => g).Count(), Is.EqualTo(Primitives.Features.Catalog.PureWorkoutTemplateCatalog.All.Length));
    }

    [Test]
    public async Task Customization_DefaultsFollowPreferences_AndPlanHonoursChoices()
    {
        _preferences.Stored = new UserPreferences([CombatSport.Kickboxing], TrainingMode.Shadowboxing, excludedTechniqueIds: ["lead-hook"]);

        var defaults = await _custom.Handle(new GetCustomWorkoutDefaultsQuery());
        var plan = await _custom.Handle(new PlanCustomWorkoutQuery(defaults with { RoundCount = 3, Rest = TimeSpan.FromSeconds(30) }));

        Assert.That(defaults.Sport, Is.EqualTo(CombatSport.Kickboxing));
        Assert.That(defaults.TrainingMode, Is.EqualTo(TrainingMode.Shadowboxing));
        Assert.That(defaults.ExcludedTechniqueIds, Is.EqualTo(new[] { "lead-hook" }));
        Assert.That(plan.Rounds, Has.Length.EqualTo(3));
        Assert.That(plan.Rounds[0].RestAfter, Is.EqualTo(TimeSpan.FromSeconds(30)));
        Assert.That(plan.TrainingMode, Is.EqualTo(TrainingMode.Shadowboxing));
    }

    [Test]
    public async Task GoalWorkouts_ArePlannedForEveryGoalInOrder()
    {
        var goals = await _home.Handle(new GetGoalWorkoutsQuery());

        Assert.That(goals.Select(g => g.Objective), Is.EqualTo(PureHomeGoals.Goals.Select(g => g.Objective)));
        Assert.That(goals.Select(g => g.Plan.Objective), Is.EqualTo(goals.Select(g => g.Objective)));
        Assert.That(goals.All(g => g.Plan.Rounds.Length >= 1), Is.True);
    }
}
