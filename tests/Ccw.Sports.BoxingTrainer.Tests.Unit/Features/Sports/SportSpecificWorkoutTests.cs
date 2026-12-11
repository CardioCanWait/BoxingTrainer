using Ccw.Sports.BoxingTrainer.Domain.Planning;
using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Domain.Validation;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Customization;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Sports;

/// <summary>Custom and Home workouts must follow the chosen sports, and every weapon left on must be able to appear.</summary>
[TestFixture]
public sealed class SportSpecificWorkoutTests
{
    private static CustomWorkoutOptions Defaults(params CombatSport[] sports) => PureCustomWorkoutRequest.Defaults(sports, TrainingMode.HeavyBag, []);

    private static CustomWorkoutOptions Compose(CustomWorkoutOptions defaults, bool kicks, bool knees, bool elbows) =>
        PureCustomWorkoutRequest.Compose(defaults, objectiveIndex: 0, shadowboxing: false, rounds: 4, roundSeconds: 180, restSeconds: 60,
            kicks, knees, elbows, includeDefense: true);

    private static HashSet<TechniqueCategory> Categories(WorkoutPlan plan) =>
        [.. plan.Rounds.SelectMany(r => r.Drills).SelectMany(d => d.Techniques).Select(t => t.Category)];

    [Test]
    public void BoxingDefaults_LeaveKicksKneesAndElbowsOff()
    {
        var defaults = Defaults(CombatSport.Boxing);

        Assert.That(defaults.Sport, Is.EqualTo(CombatSport.Boxing));
        Assert.That(defaults.Restrictions, Is.EqualTo(new[] { RestrictableCategory.Kicks, RestrictableCategory.Knees, RestrictableCategory.Elbows }));
    }

    [Test]
    public void FocusChoices_AreTheFourProductCategories()
    {
        Assert.That(PureCustomWorkoutRequest.Objectives, Is.EqualTo(new[]
        {
            WorkoutObjective.SpeedAndPower,
            WorkoutObjective.AerobicConditioning,
            WorkoutObjective.HighIntensityIntervalTraining,
            WorkoutObjective.Technique,
        }));
    }

    [TestCase(WorkoutObjective.SpeedAndPower, 5, 120, 90, 7)]
    [TestCase(WorkoutObjective.AerobicConditioning, 4, 240, 45, 5)]
    [TestCase(WorkoutObjective.HighIntensityIntervalTraining, 8, 30, 30, 8)]
    [TestCase(WorkoutObjective.Technique, 4, 180, 45, 4)]
    public void Defaults_UseTheSelectedFocusProfile(WorkoutObjective focus, int rounds, int seconds, int restSeconds, int intensity)
    {
        var defaults = PureCustomWorkoutRequest.Defaults([CombatSport.Boxing], TrainingMode.HeavyBag, []) with { Objective = focus };

        Assert.That(PureCustomWorkoutRequest.ForFocus(defaults, focus), Is.EqualTo(defaults with
        {
            Objective = focus,
            RoundCount = rounds,
            RoundDuration = TimeSpan.FromSeconds(seconds),
            Rest = TimeSpan.FromSeconds(restSeconds),
            Intensity = intensity,
        }));
    }

    [Test]
    public void BoxingUserSelectingElbows_PlansAMuayThaiWorkout()
    {
        var options = Compose(Defaults(CombatSport.Boxing), kicks: false, knees: false, elbows: true);

        var plan = new WorkoutPlanner().Plan(PureCustomWorkoutRequest.ToRequest(options, 5));

        Assert.That(plan.Sport, Is.EqualTo(CombatSport.MuayThai));
        Assert.That(new WorkoutValidator().Validate(plan).IsValid, Is.True);
    }

    [Test]
    public void SeveralSports_SwitchingTheKicksOff_FallsBackToTheNarrowerChosenSport()
    {
        var options = Compose(Defaults(CombatSport.Boxing, CombatSport.MuayThai), kicks: false, knees: false, elbows: false);

        Assert.That(options.Sport, Is.EqualTo(CombatSport.Boxing));
    }

    [Test]
    public void AllWeaponsSelected_EveryWeaponAppearsInThePlannedWorkouts([Range(1, 10)] int seed)
    {
        var options = Defaults(CombatSport.MuayThai);

        var plan = new WorkoutPlanner().Plan(PureCustomWorkoutRequest.ToRequest(options, seed));

        Assert.That(Categories(plan), Is.SupersetOf(new[] { TechniqueCategory.Punch, TechniqueCategory.Kick, TechniqueCategory.Knee, TechniqueCategory.Elbow }));
    }

    [Test]
    public void AllWeaponsSelected_AShortSingleRoundStillPlans([Range(1, 10)] int seed)
    {
        var options = Defaults(CombatSport.MuayThai) with { RoundCount = 1, RoundDuration = TimeSpan.FromSeconds(PureCustomWorkoutRequest.MinRoundSeconds) };

        var plan = new WorkoutPlanner().Plan(PureCustomWorkoutRequest.ToRequest(options, seed));

        Assert.That(new WorkoutValidator().Validate(plan).IsValid, Is.True);
    }

    [Test]
    public void AllWeaponsSelected_ABeginnerWorkoutPlansWithoutTheWeaponsThatLevelHasNot()
    {
        var options = Defaults(CombatSport.MuayThai) with { Skill = SkillLevel.Beginner };

        var plan = new WorkoutPlanner().Plan(PureCustomWorkoutRequest.ToRequest(options, 2));

        Assert.That(Categories(plan), Does.Contain(TechniqueCategory.Kick).And.Not.Contain(TechniqueCategory.Elbow));
    }

    [Test]
    public void EveryKickExcluded_KneesAndElbowsAreStillCalled([Range(1, 10)] int seed)
    {
        var kicks = PureCustomWorkoutRequest.RestrictedTechniqueIds([RestrictableCategory.Kicks]);
        var options = PureCustomWorkoutRequest.Defaults([CombatSport.MuayThai], TrainingMode.HeavyBag, kicks);

        var plan = new WorkoutPlanner().Plan(PureCustomWorkoutRequest.ToRequest(options, seed));

        Assert.That(Categories(plan), Is.SupersetOf(new[] { TechniqueCategory.Knee, TechniqueCategory.Elbow }).And.Not.Contain(TechniqueCategory.Kick));
    }

    [Test]
    public void OpenedFromAWorkout_KeepsItsSportWhileItAllowsTheWeapons()
    {
        var plan = new WorkoutPlanner().Plan(PureCustomWorkoutRequest.ToRequest(Defaults(CombatSport.MuayThai), 3));

        var options = PureCustomWorkoutRequest.FromPlan(plan, Defaults(CombatSport.Boxing));

        Assert.That(Compose(options, kicks: false, knees: false, elbows: false).Sport, Is.EqualTo(CombatSport.MuayThai));
    }

}
