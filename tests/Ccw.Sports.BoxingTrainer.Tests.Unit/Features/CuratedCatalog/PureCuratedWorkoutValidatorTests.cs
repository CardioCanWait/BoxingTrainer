using System.Text;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.CuratedCatalog;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Workouts;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.CuratedCatalog;

[TestFixture]
public sealed class PureCuratedWorkoutValidatorTests
{
    [Test]
    public void Validate_AcceptsMatchingWorkout()
    {
        var bytes = CuratedCatalogFixtures.WorkoutBytes();

        var result = PureCuratedWorkoutValidator.Validate(CuratedCatalogFixtures.EntryFor(bytes), bytes);

        Assert.That(result.IsValid, Is.True);
        Assert.That(result.Plan!.Id, Is.EqualTo("w1"));
    }

    [Test]
    public void Validator_RefusesOldStyleWorkout()
    {
        var bytes = CuratedCatalogFixtures.WorkoutBytes(WorkoutPlanFixtures.Workout());

        var result = PureCuratedWorkoutValidator.Validate(CuratedCatalogFixtures.EntryFor(bytes), bytes);

        Assert.That(result.Failure, Is.EqualTo(CuratedWorkoutFailure.OldStyle));
    }

    [Test]
    public void Validate_RejectsSizeMismatch()
    {
        var bytes = CuratedCatalogFixtures.WorkoutBytes();
        var entry = CuratedCatalogFixtures.EntryFor(bytes);

        var result = PureCuratedWorkoutValidator.Validate(entry, bytes.AsSpan(0, bytes.Length - 1));

        Assert.That(result.Failure, Is.EqualTo(CuratedWorkoutFailure.SizeMismatch));
    }

    [Test]
    public void Validate_RejectsTamperedContent()
    {
        var bytes = CuratedCatalogFixtures.WorkoutBytes();
        var entry = CuratedCatalogFixtures.EntryFor(bytes);
        var tampered = (byte[])bytes.Clone();
        tampered[^3] ^= 0x01;

        var result = PureCuratedWorkoutValidator.Validate(entry, tampered);

        Assert.That(result.Failure, Is.EqualTo(CuratedWorkoutFailure.HashMismatch));
    }

    [Test]
    public void Validate_RejectsInvalidUtf8()
    {
        byte[] bytes = [0xFF, 0xFE, 0xFD];

        var result = PureCuratedWorkoutValidator.Validate(CuratedCatalogFixtures.EntryFor(bytes), bytes);

        Assert.That(result.Failure, Is.EqualTo(CuratedWorkoutFailure.NotUtf8));
    }

    [Test]
    public void Validate_RejectsNonWorkoutJson()
    {
        var bytes = Encoding.UTF8.GetBytes("""{"schemaVersion":9}""");

        var result = PureCuratedWorkoutValidator.Validate(CuratedCatalogFixtures.EntryFor(bytes), bytes);

        Assert.That(result.Failure, Is.EqualTo(CuratedWorkoutFailure.InvalidWorkout));
    }

    [Test]
    public void Validate_RejectsIdThatDiffersFromEntry()
    {
        var bytes = CuratedCatalogFixtures.WorkoutBytes();

        var result = PureCuratedWorkoutValidator.Validate(CuratedCatalogFixtures.EntryFor(bytes, id: "other"), bytes);

        Assert.That(result.Failure, Is.EqualTo(CuratedWorkoutFailure.IdMismatch));
    }

    [Test]
    public void Validate_RejectsTechniqueTheSportDoesNotPermit()
    {
        var bytes = CuratedCatalogFixtures.WorkoutBytes(CuratedCatalogFixtures.BoxingWorkoutWithKick());

        var result = PureCuratedWorkoutValidator.Validate(CuratedCatalogFixtures.EntryFor(bytes), bytes);

        Assert.That(result.Failure, Is.EqualTo(CuratedWorkoutFailure.UnsupportedTechnique));
    }

    [Test]
    public void Validate_RejectsUnsupportedTechniqueInWarmUp()
    {
        var round = WorkoutPlanFixtures.Round("r1", drills: WorkoutPlanFixtures.CalledDrill("r1-call"));
        var warmUp = WorkoutPlanFixtures.Round("warm-up", drills: new DrillPlan(
            "warm-up-kick", WorkoutObjective.Technique, DrillExecutionMode.CalledCombination,
            [WorkoutPlanFixtures.RearLowKick()], TimeSpan.FromSeconds(10), TimeSpan.FromMilliseconds(450),
            performTime: TimeSpan.FromSeconds(4)));
        var plan = WorkoutPlanFixtures.Workout([round], warmUp);
        var bytes = CuratedCatalogFixtures.WorkoutBytes(plan);

        var result = PureCuratedWorkoutValidator.Validate(CuratedCatalogFixtures.EntryFor(bytes), bytes);

        Assert.That(result.Failure, Is.EqualTo(CuratedWorkoutFailure.UnsupportedTechnique));
    }

    [Test]
    public void Validate_RejectsRemovedStanceSwitchFromLegacyWorkout()
    {
        var drill = new DrillPlan("legacy", WorkoutObjective.Technique, DrillExecutionMode.CalledCombination,
            [new TechniqueCall("switch-stance", TechniqueCategory.Footwork)], TimeSpan.FromSeconds(10), TimeSpan.FromMilliseconds(450),
            performTime: TimeSpan.FromSeconds(4));
        var plan = WorkoutPlanFixtures.Workout([WorkoutPlanFixtures.Round("r1", drills: [drill])]);
        var bytes = CuratedCatalogFixtures.WorkoutBytes(plan);

        var result = PureCuratedWorkoutValidator.Validate(CuratedCatalogFixtures.EntryFor(bytes), bytes);

        Assert.That(result.Failure, Is.EqualTo(CuratedWorkoutFailure.UnsupportedTechnique));
    }

    [Test]
    public void Validate_RejectsUnsupportedTechniqueInCoolDown()
    {
        var round = WorkoutPlanFixtures.Round("r1", drills: WorkoutPlanFixtures.CalledDrill("r1-call"));
        var coolDown = WorkoutPlanFixtures.Round("cool-down", drills: new DrillPlan(
            "cool-down-kick", WorkoutObjective.Technique, DrillExecutionMode.CalledCombination,
            [WorkoutPlanFixtures.RearLowKick()], TimeSpan.FromSeconds(10), TimeSpan.FromMilliseconds(450),
            performTime: TimeSpan.FromSeconds(4)));
        var plan = WorkoutPlanFixtures.Workout([round], coolDown: coolDown);
        var bytes = CuratedCatalogFixtures.WorkoutBytes(plan);

        var result = PureCuratedWorkoutValidator.Validate(CuratedCatalogFixtures.EntryFor(bytes), bytes);

        Assert.That(result.Failure, Is.EqualTo(CuratedWorkoutFailure.UnsupportedTechnique));
    }

    [Test]
    public void Validate_AcceptsAuthoredWorkoutThatRepeatsOneCombination()
    {
        var plan = WorkoutPlanFixtures.Workout(generatorVersion: WorkoutPlan.AuthoredGeneratorVersion);
        var bytes = CuratedCatalogFixtures.WorkoutBytes(plan);

        var result = PureCuratedWorkoutValidator.Validate(CuratedCatalogFixtures.EntryFor(bytes), bytes);

        Assert.That(result.IsValid, Is.True, result.Message);
    }

    [Test]
    public void Validate_RejectsLowKickUnderARulesetThatBansIt()
    {
        var drill = new DrillPlan("low", WorkoutObjective.Technique, DrillExecutionMode.CalledCombination,
            [WorkoutPlanFixtures.RearLowKick()], TimeSpan.FromSeconds(10), TimeSpan.FromMilliseconds(450), performTime: TimeSpan.FromSeconds(3));
        var plan = new WorkoutPlan("w1", CombatSport.Kickboxing, "full-contact", WorkoutObjective.Technique, SkillLevel.Beginner,
            TrainingMode.HeavyBag, 4, [WorkoutPlanFixtures.Round("r1", drills: [drill])], generatorVersion: WorkoutPlan.AuthoredGeneratorVersion);
        var bytes = CuratedCatalogFixtures.WorkoutBytes(plan);

        var result = PureCuratedWorkoutValidator.Validate(CuratedCatalogFixtures.EntryFor(bytes), bytes);

        Assert.That(result.Failure, Is.EqualTo(CuratedWorkoutFailure.UnsupportedTechnique));
    }

    [Test]
    public void Validate_RejectsMoveDeclaredUnderAnotherCategory()
    {
        var drill = new DrillPlan("disguised", WorkoutObjective.Technique, DrillExecutionMode.CalledCombination,
            [new TechniqueCall("rear-low-kick", TechniqueCategory.Punch)], TimeSpan.FromSeconds(10), TimeSpan.FromMilliseconds(450),
            performTime: TimeSpan.FromSeconds(3));
        var bytes = CuratedCatalogFixtures.WorkoutBytes(WorkoutPlanFixtures.Workout([WorkoutPlanFixtures.Round("r1", drills: [drill])]));

        var result = PureCuratedWorkoutValidator.Validate(CuratedCatalogFixtures.EntryFor(bytes), bytes);

        Assert.That(result.Failure, Is.EqualTo(CuratedWorkoutFailure.UnsupportedTechnique));
    }
}
