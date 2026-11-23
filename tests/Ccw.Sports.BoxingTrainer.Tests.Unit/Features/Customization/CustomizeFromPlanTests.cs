using Ccw.Foundation.Logging.Abstractions;
using Ccw.Sports.BoxingTrainer.Application.Features.Customization.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Customization.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Planning.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services;
using Ccw.Sports.BoxingTrainer.Domain.Planning;
using Ccw.Sports.BoxingTrainer.Domain.Validation;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Maui.Features.Customize.ViewModels;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Navigation;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Customization;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.UserData;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Support;
using NSubstitute;
using NUnit.Framework;
using static Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Workouts.WorkoutPlanFixtures;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Customization;

/// <summary>
/// Customize opened from a tapped workout: the options read off the workout (shape, equipment, technique families it never uses), the Application query,
/// the one-shot hand-off and the screen's prefilled controls. Opening it without a workout keeps the preference defaults.
/// </summary>
[TestFixture]
public sealed class CustomizeFromPlanTests
{
    private static CustomWorkoutOptions Defaults() => PureCustomWorkoutRequest.Defaults(CombatSport.Kickboxing, TrainingMode.HeavyBag, ["slip"]);

    private static DrillPlan KickDrill(string id = "dk") =>
        new(id, WorkoutObjective.Technique, DrillExecutionMode.IndividualCommands, [Jab(), RearLowKick()], TimeSpan.FromSeconds(60), TimeSpan.FromSeconds(2));

    private static DrillPlan DefenseDrill(string id = "dd") =>
        new(id, WorkoutObjective.Technique, DrillExecutionMode.IndividualCommands, [new TechniqueCall("slip", TechniqueCategory.Defense)], TimeSpan.FromSeconds(60), TimeSpan.FromSeconds(2));

    [Test]
    public void FromPlan_CopiesTheShapeOfTheWorkout()
    {
        var plan = Workout([Round("r1", 120, 45), Round("r2", 120, 45), Round("r3", 120, 45)]);

        var options = PureCustomWorkoutRequest.FromPlan(plan, Defaults());

        Assert.That(options.Sport, Is.EqualTo(CombatSport.Boxing));
        Assert.That(options.TrainingMode, Is.EqualTo(TrainingMode.Shadowboxing));
        Assert.That(options.Objective, Is.EqualTo(WorkoutObjective.Technique));
        Assert.That(options.Skill, Is.EqualTo(SkillLevel.Beginner));
        Assert.That(options.Intensity, Is.EqualTo(4));
        Assert.That(options.RoundCount, Is.EqualTo(3));
        Assert.That(options.RoundDuration, Is.EqualTo(TimeSpan.FromMinutes(2)));
        Assert.That(options.Rest, Is.EqualTo(TimeSpan.FromSeconds(45)));
    }

    [Test]
    public void FromPlan_SwitchesOffTheFamiliesTheWorkoutNeverUses()
    {
        var boxingOnly = Workout([Round("r1", 180, 60, Drill("d1"), DefenseDrill())]);

        var options = PureCustomWorkoutRequest.FromPlan(boxingOnly, Defaults());

        Assert.That(options.Restrictions, Is.EquivalentTo(new[] { RestrictableCategory.Kicks, RestrictableCategory.Knees, RestrictableCategory.Elbows }));
    }

    [Test]
    public void FromPlan_KeepsKicksOnWhenTheWorkoutHasThem()
    {
        var kicking = Workout([Round("r1", 180, 60, KickDrill(), DefenseDrill())]);

        var options = PureCustomWorkoutRequest.FromPlan(kicking, Defaults());

        Assert.That(options.Restrictions, Does.Not.Contain(RestrictableCategory.Kicks));
        Assert.That(options.Restrictions, Does.Contain(RestrictableCategory.Knees));
    }

    [Test]
    public void FromPlan_ReadsOnlyTheMainRoundsBecauseWarmUpAndCoolDownIgnoreRestrictions()
    {
        var plan = Workout([Round("r1", 180, 60, Drill("d1"))], warmUp: Round("w", 120, 30, KickDrill("wk")), coolDown: Round("c", 90, 0, DefenseDrill("cd")));

        var options = PureCustomWorkoutRequest.FromPlan(plan, Defaults());

        Assert.That(options.Restrictions, Does.Contain(RestrictableCategory.Kicks));
        Assert.That(options.Restrictions, Does.Contain(RestrictableCategory.Defense));
    }

    [Test]
    public void FromPlan_CarriesTheUsersExcludedTechniquesAndClampsToTheOfferedRanges()
    {
        var plan = Workout([Round("r1", 700, 0), Round("r2", 700, 0)]);

        var options = PureCustomWorkoutRequest.FromPlan(plan, Defaults());

        Assert.That(options.ExcludedTechniqueIds, Is.EqualTo(new[] { "slip" }));
        Assert.That(options.RoundDuration, Is.EqualTo(TimeSpan.FromSeconds(PureCustomWorkoutRequest.MaxRoundSeconds)));
        Assert.That(options.Rest, Is.EqualTo(Defaults().Rest), "a workout without a rest keeps the default rest");
    }

    [Test]
    public void FromPlan_OfAWorkoutUsingEveryFamilyRestrictsNothing()
    {
        var elbow = new DrillPlan("de", WorkoutObjective.Technique, DrillExecutionMode.IndividualCommands, [new TechniqueCall("lead-elbow", TechniqueCategory.Elbow)], TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(2));
        var knee = new DrillPlan("dn", WorkoutObjective.Technique, DrillExecutionMode.IndividualCommands, [new TechniqueCall("lead-knee", TechniqueCategory.Knee)], TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(2));
        var plan = Workout([Round("r1", 180, 60, KickDrill("k1"), DefenseDrill("e1"), elbow, knee)]);

        Assert.That(PureCustomWorkoutRequest.FromPlan(plan, Defaults()).Restrictions, Is.Empty);
    }

    [Test]
    public void FromPlan_ClampsRoundCountAndSnapsRestToTheStepAndRange()
    {
        var manyRounds = Workout([.. Enumerable.Range(1, 15).Select(i => Round($"r{i}", 180, 50))]);
        var longRest = Workout([Round("r1", 180, 180), Round("r2", 180, 180)]);

        var many = PureCustomWorkoutRequest.FromPlan(manyRounds, Defaults());
        var longer = PureCustomWorkoutRequest.FromPlan(longRest, Defaults());

        Assert.That(many.RoundCount, Is.EqualTo(PureCustomWorkoutRequest.MaxRounds));
        Assert.That(many.Rest, Is.EqualTo(TimeSpan.FromSeconds(50)));
        Assert.That(longer.Rest, Is.EqualTo(TimeSpan.FromSeconds(PureCustomWorkoutRequest.MaxRestSeconds)));
    }

    [Test]
    public void FromPlan_OfASingleRoundKeepsTheDefaultRestBecauseItsRestIsTheCoolDownTransition()
    {
        var single = Workout([Round("r1", 180, 20)], coolDown: Round("c", 90, 0));

        Assert.That(PureCustomWorkoutRequest.FromPlan(single, Defaults()).Rest, Is.EqualTo(Defaults().Rest));
    }

    [Test]
    public void FromPlan_RejectsNullArguments()
    {
        Assert.Throws<ArgumentNullException>(() => PureCustomWorkoutRequest.FromPlan(null!, Defaults()));
        Assert.Throws<ArgumentNullException>(() => PureCustomWorkoutRequest.FromPlan(Workout(), null!));
    }

    [Test]
    public void FromPlan_OfAPlannedWorkoutYieldsOptionsThatPlanAgain()
    {
        var restricted = Defaults() with { Restrictions = [RestrictableCategory.Kicks, RestrictableCategory.Knees, RestrictableCategory.Elbows] };
        var plan = new WorkoutPlanner().Plan(PureCustomWorkoutRequest.ToRequest(restricted, 7));

        var options = PureCustomWorkoutRequest.FromPlan(plan, Defaults());
        var again = new WorkoutPlanner().Plan(PureCustomWorkoutRequest.ToRequest(options, 8));

        Assert.That(options.Restrictions, Does.Contain(RestrictableCategory.Kicks));
        Assert.That(options.RoundCount, Is.EqualTo(plan.Rounds.Length));
        Assert.That(again.Rounds, Has.Length.EqualTo(plan.Rounds.Length));
    }

    [Test]
    public async Task Service_ReadsTheOptionsOfThePlan()
    {
        var custom = CreateService();

        var options = await custom.Handle(new GetCustomWorkoutForPlanQuery(Workout([Round("r1"), Round("r2")])));

        Assert.That(options.RoundCount, Is.EqualTo(2));
        Assert.That(options.TrainingMode, Is.EqualTo(TrainingMode.Shadowboxing));
        Assert.ThrowsAsync<ArgumentNullException>(() => custom.Handle((GetCustomWorkoutForPlanQuery)null!));
    }

    [Test]
    public async Task Launcher_HandsTheWorkoutOverOnceAndOpensCustomize()
    {
        var navigation = Substitute.For<IAppNavigationService>();
        var launcher = new WorkoutCustomizeLauncher(navigation);
        var plan = Workout();

        await launcher.OpenAsync(plan);

        await navigation.Received(1).NavigateToCustomizeAsync();
        Assert.That(launcher.Take(), Is.SameAs(plan));
        Assert.That(launcher.Take(), Is.Null);
        Assert.ThrowsAsync<ArgumentNullException>(() => launcher.OpenAsync(null!));
    }

    [Test]
    public async Task ViewModel_OpenedFromAWorkoutIsPrefilledFromIt()
    {
        var launcher = new WorkoutCustomizeLauncher(Substitute.For<IAppNavigationService>());
        var viewModel = CreateViewModel(launcher);
        await launcher.OpenAsync(Workout([
            Round("r1", 120, 45, KickDrill("k1"), DefenseDrill("e1")),
            Round("r2", 120, 45, KickDrill("k2"), DefenseDrill("e2")),
            Round("r3", 120, 45, KickDrill("k3"), DefenseDrill("e3"))]));

        await viewModel.LoadCommand.ExecuteAsync(null);

        Assert.That(viewModel.Rounds, Is.EqualTo(3));
        Assert.That(viewModel.RoundSeconds, Is.EqualTo(120));
        Assert.That(viewModel.RestSeconds, Is.EqualTo(45));
        Assert.That(viewModel.IsHeavyBag, Is.False);
        Assert.That(viewModel.IncludeKicks, Is.True);
        Assert.That(viewModel.IncludeKnees, Is.False);
        Assert.That(viewModel.IncludeElbows, Is.False);
        Assert.That(viewModel.IncludeDefense, Is.True);
    }

    [Test]
    public async Task ViewModel_KeepsThePrefillWhenTheScreenAppearsAgain()
    {
        var launcher = new WorkoutCustomizeLauncher(Substitute.For<IAppNavigationService>());
        var viewModel = CreateViewModel(launcher);
        await launcher.OpenAsync(Workout([Round("r1", 120, 45), Round("r2", 120, 45), Round("r3", 120, 45)]));

        await viewModel.LoadCommand.ExecuteAsync(null);
        await viewModel.LoadCommand.ExecuteAsync(null);

        Assert.That(viewModel.Rounds, Is.EqualTo(3));
    }

    [Test]
    public async Task ViewModel_OpenedWithoutAWorkoutUsesThePreferenceDefaults()
    {
        var viewModel = CreateViewModel(new WorkoutCustomizeLauncher(Substitute.For<IAppNavigationService>()));

        await viewModel.LoadCommand.ExecuteAsync(null);

        Assert.That(viewModel.Rounds, Is.EqualTo(Defaults().RoundCount));
        Assert.That(new[] { viewModel.IncludeKicks, viewModel.IncludeKnees, viewModel.IncludeElbows, viewModel.IncludeDefense }, Is.All.True);
    }

    private static CustomWorkoutService CreateService() =>
        new(new UserPreferencesService(new InMemoryUserPreferencesPort()), new WorkoutPlanningService(new WorkoutPlanner(), new WorkoutValidator()), new MutableClock(DateTimeOffset.UnixEpoch));

    private static CustomizeViewModel CreateViewModel(WorkoutCustomizeLauncher customizeLauncher) => new(
        CreateService(),
        new WorkoutTexts(),
        new WorkoutLaunchService(Substitute.For<IAppNavigationService>()),
        customizeLauncher,
        Substitute.For<IAppNavigationService>(),
        Substitute.For<IAppLogger>());
}
