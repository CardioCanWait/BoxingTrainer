using System.Diagnostics.CodeAnalysis;
using Ccw.Foundation.Logging.Abstractions;
using Ccw.Sports.BoxingTrainer.Application.Features.Catalog.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Home.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Planning.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.CuratedCatalog.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.CuratedCatalog.Queries;
using Ccw.Sports.BoxingTrainer.Domain.Planning;
using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Domain.Validation;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Maui.Features.Home.ViewModels;
using Ccw.Sports.BoxingTrainer.Maui.Features.StartWorkout.ViewModels;
using Ccw.Sports.BoxingTrainer.Maui;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Navigation;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Workouts;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Adaptation;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.CuratedCatalog;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.UserData;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Support;
using NSubstitute;
using NUnit.Framework;
using static Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Workouts.WorkoutPlanFixtures;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Workouts;

[TestFixture]
public sealed class HomeWorkoutChooserEntryPointTests
{
    private IAppNavigationService _navigation = null!;
    private WorkoutLaunchService _launcher = null!;
    private StartWorkoutSheetService _sheet = null!;
    private StartWorkoutSheetViewModel? _shown;

    [SetUp]
    public void SetUp()
    {
        _shown = null;
        _navigation = Substitute.For<IAppNavigationService>();
        _navigation.ShowStartWorkoutSheetAsync(Arg.Do<StartWorkoutSheetViewModel>(vm => _shown = vm), Arg.Any<PopupCloser>()).Returns(Task.CompletedTask);
        (_launcher, _sheet) = TestStartWorkout.Create(_navigation);
    }

    private HomeViewModel CreateHomeViewModel(TimeProvider? time = null) => CreateHomeViewModel(
        new CuratedCatalogService(new FakeCatalogSource { Online = false }, new InMemoryCuratedCache()),
        time ?? new MutableClock(DateTimeOffset.UnixEpoch));

    private HomeViewModel CreateHomeViewModel(CuratedCatalogService curated, TimeProvider? time = null)
    {
        var clock = time ?? new MutableClock(DateTimeOffset.UnixEpoch);
        var preferences = new UserPreferencesService(new InMemoryUserPreferencesPort());
        var catalog = new WorkoutCatalogService(preferences, new WorkoutPlanningService(new WorkoutPlanner(), new WorkoutValidator()), AdaptationFixtures.Service());
        var proposals = new DailyHomeWorkoutProposalService(curated, catalog, preferences, clock);
        var homeSheet = new StartWorkoutSheetService(_navigation, _launcher, preferences, new WorkoutTexts(), Substitute.For<IAppLogger>(), curated, catalog);
        return new HomeViewModel(proposals, new WorkoutTexts(), homeSheet, _navigation, Substitute.For<IAppLogger>());
    }

    [Test]
    public async Task FeaturedCardTapAndStartButtonOpenChooserWithoutStarting()
    {
        var viewModel = CreateHomeViewModel(await TestSyncedCuratedCatalog.CreateAsync());
        await viewModel.LoadCommand.ExecuteAsync(null);

        await viewModel.OpenSheetCommand.ExecuteAsync(null);
        Assert.That(_shown?.HasWorkoutChoices, Is.True);
        Assert.That(_shown?.WorkoutChoices.Last().Title, Is.Not.Empty);
        var firstChoices = _shown!.WorkoutChoices.Select(choice => choice.Plan.Id).ToArray();
        var firstSelection = _shown.SelectedWorkout?.Plan.Id;
        _shown = null;
        await viewModel.StartRecommendedCommand.ExecuteAsync(null);

        await _navigation.DidNotReceive().NavigateToActiveWorkoutAsync();
        Assert.That(_launcher.Pending, Is.Null);
        Assert.That(_shown?.HasWorkoutChoices, Is.True);
        Assert.That(_shown?.WorkoutChoices.Select(choice => choice.Plan.Id), Is.EqualTo(firstChoices));
        Assert.That(_shown?.SelectedWorkout?.Plan.Id, Is.EqualTo(firstSelection));
    }

    [Test]
    public async Task CompactGoalCardOpensMatchingChooserAndKeepsRefreshedRandomPlan()
    {
        var viewModel = CreateHomeViewModel(await TestSyncedCuratedCatalog.CreateAsync());
        await viewModel.LoadCommand.ExecuteAsync(null);

        Assert.That(viewModel.HasGoalCards, Is.True);
        Assert.That(viewModel.GoalCards, Has.Count.EqualTo(4));
        Assert.That(viewModel.GoalCards.Select(card => card.Plan.Objective).Distinct(), Is.EquivalentTo(WorkoutFocusCatalog.All));
        Assert.That(viewModel.GoalCards.Select(card => (card.Row, card.Column)), Is.EqualTo(new[] { (0, 0), (0, 1), (1, 0), (1, 1) }));
        Assert.That(viewModel.GoalCards.All(card => card.Title.Length > 0 && card.Description.Length > 0 && card.Summary.Length > 0), Is.True);

        foreach (var card in viewModel.GoalCards)
        {
            await viewModel.OpenGoalCommand.ExecuteAsync(card);
            var shown = _shown ?? throw new AssertionException("The Home goal card did not open the chooser.");
            await shown.SelectionGeneration;

            Assert.That(shown.HasWorkoutChoices, Is.True);
            Assert.That(shown.SelectedWorkout?.Plan.Objective, Is.EqualTo(card.Plan.Objective));
            Assert.That(shown.WorkoutChoices.Last().IsRandom, Is.True);
            Assert.That(shown.SelectedWorkout?.Plan.Rounds, Is.Not.Empty);
            _shown = null;
        }
    }

    [Test]
    [SuppressMessage("Maintainability", "CA1506:Avoid excessive class coupling", Justification = "This integration test explicitly wires catalog, preferences, navigation, and the Home chooser to verify the cross-service handoff.")]
    public async Task TemplateProposalDefaultsToFirstMatchingAuthoredChoice()
    {
        var curated = await TestSyncedCuratedCatalog.CreateAsync();
        var authored = (await curated.Handle(new GetCuratedWorkoutsQuery()))
            .Select(item => item.Plan)
            .First(plan => plan.Sport == CombatSport.Boxing && plan.Objective == Workout().Objective);
        var proposal = new WorkoutPlan("template-proposal-test", authored.Sport, authored.RulesetId, authored.Objective, authored.SkillLevel,
            authored.TrainingMode, authored.Intensity, authored.Rounds, authored.WarmUp, authored.CoolDown, authored.TemplateId, generatorVersion: "generated-test");
        var preferences = new UserPreferencesService(new InMemoryUserPreferencesPort());
        var catalog = new WorkoutCatalogService(preferences, new WorkoutPlanningService(new WorkoutPlanner(), new WorkoutValidator()), AdaptationFixtures.Service());
        _sheet = new StartWorkoutSheetService(_navigation, _launcher, preferences, new WorkoutTexts(), Substitute.For<IAppLogger>(), curated, catalog);

        await _sheet.ShowHomeAsync(proposal);

        Assert.That(_shown?.HasWorkoutChoices, Is.True);
        Assert.That(_shown?.SelectedWorkout?.IsRandom, Is.False);
        Assert.That(_shown?.SelectedWorkout?.Plan.Id, Is.EqualTo(authored.Id));
        Assert.That(_shown?.WorkoutChoices.Last().Title, Is.EqualTo(AppResources.RandomizedWorkout));
        Assert.That(_shown?.WorkoutChoices.Last().Subtitle, Is.EqualTo(AppResources.HomeRandomWorkoutDetails));
    }

    [Test]
    [SuppressMessage("Maintainability", "CA1506:Avoid excessive class coupling", Justification = "This regression test wires preference failure through the Home chooser to verify cached choices remain available.")]
    public async Task PreferenceReadFailureKeepsCachedAuthoredChoiceAvailable()
    {
        var curated = new CuratedCatalogService(new FakeCatalogSource { Online = false }, CuratedCatalogFixtures.KickboxingCatalog());
        var authored = (await curated.Handle(new GetCuratedWorkoutsQuery()))
            .Select(item => item.Plan)
            .First(plan => plan.Sport == CombatSport.Kickboxing && plan.Objective == Workout().Objective);
        var brokenPreferences = new UserPreferencesService(new InMemoryUserPreferencesPort
        {
            Failure = new UserDataStoreException(UserDataStoreError.Unavailable, "preferences unavailable"),
        });
        var catalog = new WorkoutCatalogService(brokenPreferences, new WorkoutPlanningService(new WorkoutPlanner(), new WorkoutValidator()), AdaptationFixtures.Service());
        var service = new StartWorkoutSheetService(_navigation, _launcher, brokenPreferences, new WorkoutTexts(), Substitute.For<IAppLogger>(), curated, catalog);
        var proposal = new WorkoutPlan("preference-read-failure-proposal", authored.Sport, authored.RulesetId, authored.Objective, authored.SkillLevel,
            authored.TrainingMode, authored.Intensity, authored.Rounds, authored.WarmUp, authored.CoolDown, authored.TemplateId, generatorVersion: "generated-test");

        await service.ShowHomeAsync(proposal);

        Assert.That(_shown?.WorkoutChoices.Select(choice => choice.Plan.Id), Does.Contain(authored.Id));
        Assert.That(_shown?.SelectedWorkout?.Plan.Id, Is.EqualTo(authored.Id));
    }

    [Test]
    [SuppressMessage("Maintainability", "CA1506:Avoid excessive class coupling", Justification = "This regression test checks authored round preservation and current warm-up exclusions through the Home service handoff.")]
    public async Task HomeChooserKeepsAuthoredRoundsAndAppliesCurrentWarmUpExclusions()
    {
        var curated = await TestSyncedCuratedCatalog.CreateAsync();
        var authored = (await curated.Handle(new GetCuratedWorkoutsQuery()))
            .Select(item => item.Plan)
            .First(plan => plan.Sport == CombatSport.Boxing && plan.Objective == Workout().Objective);
        var excluded = Ccw.Sports.BoxingTrainer.Domain.Techniques.TechniqueCatalog.Default
            .InCategory(Ccw.Sports.BoxingTrainer.Domain.Workouts.TechniqueCategory.WarmUp)
            .Select(technique => technique.Id)
            .ToArray();
        var preferences = new UserPreferencesService(new InMemoryUserPreferencesPort
        {
            Stored = new UserPreferences([CombatSport.Boxing], TrainingMode.HeavyBag, excludedTechniqueIds: excluded),
        });
        var catalog = new WorkoutCatalogService(preferences, new WorkoutPlanningService(new WorkoutPlanner(), new WorkoutValidator()), AdaptationFixtures.Service());
        var service = new StartWorkoutSheetService(_navigation, _launcher, preferences, new WorkoutTexts(), Substitute.For<IAppLogger>(), curated, catalog);
        var proposal = new WorkoutPlan("warm-up-exclusion-proposal", authored.Sport, authored.RulesetId, authored.Objective, authored.SkillLevel,
            authored.TrainingMode, authored.Intensity, authored.Rounds, authored.WarmUp, authored.CoolDown, authored.TemplateId, generatorVersion: "generated-test");

        await service.ShowHomeAsync(proposal);

        var shown = _shown ?? throw new AssertionException("The Home chooser did not open.");
        var selected = shown.WorkoutChoices.First(choice => choice.Plan.Id == authored.Id).Plan;
        var expected = Ccw.Sports.BoxingTrainer.Primitives.Features.Workouts.PureCalmBlocks.Apply(authored, excluded);
        Assert.That(selected.Rounds, Is.EqualTo(authored.Rounds));
        Assert.That(selected.WarmUp, Is.EqualTo(expected.WarmUp));
        Assert.That(selected.CoolDown, Is.EqualTo(expected.CoolDown));
    }

    [Test]
    [SuppressMessage("Maintainability", "CA1506:Avoid excessive class coupling", Justification = "This integration test explicitly wires a mixed cached catalog to verify chooser filtering and stable authored ordering.")]
    public async Task ChooserFiltersBySportAndObjectiveAndKeepsCatalogOrder()
    {
        var sourcePlan = Workout();
        var first = CopyPlan(sourcePlan, "boxing-technique-a", CombatSport.Boxing, sourcePlan.Objective, SkillLevel.Beginner);
        var second = CopyPlan(sourcePlan, "boxing-technique-b", CombatSport.Boxing, sourcePlan.Objective, SkillLevel.Advanced);
        var otherSport = CopyPlan(sourcePlan, "kickboxing-technique", CombatSport.Kickboxing, sourcePlan.Objective, SkillLevel.Intermediate);
        var otherObjective = CopyPlan(sourcePlan, "boxing-aerobic", CombatSport.Boxing, WorkoutObjective.AerobicConditioning, SkillLevel.Intermediate);
        var curated = new CuratedCatalogService(new FakeCatalogSource { Online = false }, CuratedCatalogFixtures.Catalog(first, otherSport, second, otherObjective));
        var proposal = CopyPlan(sourcePlan, "template-proposal-filter-test", CombatSport.Boxing, sourcePlan.Objective, SkillLevel.Intermediate, "generated-test");
        var preferences = new UserPreferencesService(new InMemoryUserPreferencesPort());
        var catalog = new WorkoutCatalogService(preferences, new WorkoutPlanningService(new WorkoutPlanner(), new WorkoutValidator()), AdaptationFixtures.Service());
        _sheet = new StartWorkoutSheetService(_navigation, _launcher, preferences, new WorkoutTexts(), Substitute.For<IAppLogger>(), curated, catalog);

        await _sheet.ShowHomeAsync(proposal);

        var shown = _shown ?? throw new AssertionException("The Home chooser did not open.");
        Assert.That(shown.WorkoutChoices.Select(choice => choice.Plan.Id), Is.EqualTo(new[] { first.Id, second.Id, proposal.Id }));
        Assert.That(shown.WorkoutChoices.Select(choice => choice.IsRandom), Is.EqualTo(new[] { false, false, true }));
        Assert.That(shown.SelectedWorkout?.Plan.Id, Is.EqualTo(first.Id));
        Assert.That(shown.WorkoutChoices[0].Title, Is.EqualTo(shown.WorkoutChoices[1].Title));
        Assert.That(shown.WorkoutChoices[0].Subtitle, Is.Not.EqualTo(shown.WorkoutChoices[1].Subtitle));
        Assert.That(shown.WorkoutChoices[0].Plan.Rounds, Is.EqualTo(first.Rounds));
        Assert.That(shown.WorkoutChoices[1].Plan.Rounds, Is.EqualTo(second.Rounds));
    }

    [Test]
    [SuppressMessage("Maintainability", "CA1506:Avoid excessive class coupling", Justification = "This integration test verifies each Home random reselection reaches real catalog planning with a fresh seed.")]
    public async Task ReselectingRandomHomeChoiceGetsFreshCatalogPlan()
    {
        var sourcePlan = Workout();
        var authored = CopyPlan(sourcePlan, "random-reselection-authored", CombatSport.Boxing, sourcePlan.Objective, SkillLevel.Beginner);
        var curated = new CuratedCatalogService(new FakeCatalogSource { Online = false }, CuratedCatalogFixtures.Catalog(authored));
        var preferences = new UserPreferencesService(new InMemoryUserPreferencesPort());
        var catalog = new WorkoutCatalogService(preferences, new WorkoutPlanningService(new WorkoutPlanner(), new WorkoutValidator()), AdaptationFixtures.Service());
        var service = new StartWorkoutSheetService(_navigation, _launcher, preferences, new WorkoutTexts(), Substitute.For<IAppLogger>(), curated, catalog);
        var proposal = CopyPlan(sourcePlan, authored.Id, CombatSport.Boxing, sourcePlan.Objective, SkillLevel.Intermediate, "generated-test");

        async Task<string?> SelectRandomAndStartAsync()
        {
            await service.ShowHomeAsync(proposal);
            var shown = _shown ?? throw new AssertionException("The Home chooser did not open.");
            shown.SelectedWorkout = shown.WorkoutChoices.Single(choice => choice.IsRandom);
            await shown.SelectionGeneration;
            Assert.That(shown.HasGenerationFailed, Is.False);
            await shown.StartCommand.ExecuteAsync(null);
            return _launcher.Pending?.Id;
        }

        var firstId = await SelectRandomAndStartAsync();
        var secondId = await SelectRandomAndStartAsync();

        Assert.That(secondId, Is.Not.EqualTo(firstId));
    }

    [Test]
    [SuppressMessage("Maintainability", "CA1506:Avoid excessive class coupling", Justification = "This integration test explicitly wires the disabled-sport catalog and Home chooser to verify the safe failure handoff.")]
    public async Task DisabledSportShowsRetryableErrorInsteadOfOfferingCachedPlan()
    {
        var curated = new CuratedCatalogService(new FakeCatalogSource { Online = false }, CuratedCatalogFixtures.KickboxingCatalog());
        var authored = (await curated.Handle(new GetCuratedWorkoutsQuery()))
            .Select(item => item.Plan)
            .First(plan => plan.Sport == CombatSport.Kickboxing && plan.Objective == Workout().Objective);
        var proposal = new WorkoutPlan("disabled-sport-proposal", authored.Sport, authored.RulesetId, authored.Objective, authored.SkillLevel,
            authored.TrainingMode, authored.Intensity, authored.Rounds, authored.WarmUp, authored.CoolDown, authored.TemplateId, generatorVersion: "generated-test");
        var store = new InMemoryUserPreferencesPort { Stored = new UserPreferences([CombatSport.Boxing], TrainingMode.HeavyBag) };
        var preferences = new UserPreferencesService(store);
        var catalog = new WorkoutCatalogService(preferences, new WorkoutPlanningService(new WorkoutPlanner(), new WorkoutValidator()), AdaptationFixtures.Service());
        _sheet = new StartWorkoutSheetService(_navigation, _launcher, preferences, new WorkoutTexts(), Substitute.For<IAppLogger>(), curated, catalog);

        await _sheet.ShowHomeAsync(proposal);
        await _shown!.SelectionGeneration;

        Assert.That(_shown.WorkoutChoices, Has.Count.EqualTo(1));
        Assert.That(_shown.SelectedWorkout?.IsRandom, Is.True);
        Assert.That(_shown.HasGenerationFailed, Is.True);
        Assert.That(_shown.CanUseActions, Is.False);
        await _shown.StartCommand.ExecuteAsync(null);
        await _navigation.DidNotReceive().NavigateToActiveWorkoutAsync();
    }

    [Test]
    [SuppressMessage("Maintainability", "CA1506:Avoid excessive class coupling", Justification = "This integration test explicitly wires catalog, preferences, and the Home chooser to verify the empty-cache fallback.")]
    public async Task EmptyCuratedCacheKeepsRandomizedChoiceAvailable()
    {
        var curated = new CuratedCatalogService(new FakeCatalogSource { Online = false }, new InMemoryCuratedCache());
        var preferences = new UserPreferencesService(new InMemoryUserPreferencesPort());
        var catalog = new WorkoutCatalogService(preferences, new WorkoutPlanningService(new WorkoutPlanner(), new WorkoutValidator()), AdaptationFixtures.Service());
        _sheet = new StartWorkoutSheetService(_navigation, _launcher, preferences, new WorkoutTexts(), Substitute.For<IAppLogger>(), curated, catalog);

        await _sheet.ShowHomeAsync(Workout());
        var shown = _shown ?? throw new AssertionException("The Home chooser did not open.");
        await shown.SelectionGeneration;

        Assert.That(shown.WorkoutChoices, Has.Count.EqualTo(1));
        Assert.That(shown.SelectedWorkout?.IsRandom, Is.True);
        Assert.That(shown.HasGenerationFailed, Is.False);
        Assert.That(shown.SelectedWorkout?.Plan.Objective, Is.EqualTo(Workout().Objective));
    }

    private static WorkoutPlan CopyPlan(WorkoutPlan source, string id, CombatSport sport, WorkoutObjective objective, SkillLevel level,
        string generatorVersion = WorkoutPlan.AuthoredGeneratorVersion) =>
        new(id, sport, source.RulesetId, objective, level, source.TrainingMode, source.Intensity,
            source.Rounds, source.WarmUp, source.CoolDown, source.TemplateId, generatorVersion: generatorVersion);

    [Test]
    public async Task MissingGoalCardDoesNotOpenChooser()
    {
        var viewModel = CreateHomeViewModel();
        await viewModel.OpenGoalCommand.ExecuteAsync(null);
        await viewModel.OpenSheetCommand.ExecuteAsync(null);

        Assert.That(_shown, Is.Null);
    }

    [Test]
    public async Task FailedReloadClearsHomeCardsAndFeaturedWorkout()
    {
        var clock = new SwitchableClock(DateTimeOffset.UnixEpoch);
        var viewModel = CreateHomeViewModel(clock);
        await viewModel.LoadCommand.ExecuteAsync(null);
        Assert.That(viewModel.HasRecommendation, Is.True);
        Assert.That(viewModel.HasGoalCards, Is.True);

        clock.Fail = true;
        await viewModel.LoadCommand.ExecuteAsync(null);

        Assert.That(viewModel.HasFailed, Is.True);
        Assert.That(viewModel.HasRecommendation, Is.False);
        Assert.That(viewModel.CardTitle, Is.Empty);
        Assert.That(viewModel.CardSummary, Is.Empty);
        Assert.That(viewModel.GoalCards, Is.Empty);
        await viewModel.StartRecommendedCommand.ExecuteAsync(null);
        Assert.That(_launcher.Pending, Is.Null);
    }

    private sealed class SwitchableClock(DateTimeOffset now) : TimeProvider
    {
        public bool Fail { get; set; }
        public override DateTimeOffset GetUtcNow() => Fail ? throw new InvalidOperationException("clock failed") : now;
    }
}
