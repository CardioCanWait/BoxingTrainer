using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Workouts;

[TestFixture]
public sealed class DrillPlanTests
{
    [Test]
    public void Constructor_SnapshotsTechniques()
    {
        var source = new List<TechniqueCall> { WorkoutPlanFixtures.Jab() };
        var drill = new DrillPlan("d", WorkoutObjective.Technique, DrillExecutionMode.ContinuousSequence, source, TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(1));

        source.Add(WorkoutPlanFixtures.Cross());

        Assert.That(drill.Techniques, Has.Length.EqualTo(1));
    }

    [Test]
    public void Equality_ComparesTechniqueSequencesStructurally()
    {
        Assert.Multiple(() =>
        {
            Assert.That(WorkoutPlanFixtures.Drill(), Is.EqualTo(WorkoutPlanFixtures.Drill()));
            Assert.That(WorkoutPlanFixtures.Drill().GetHashCode(), Is.EqualTo(WorkoutPlanFixtures.Drill().GetHashCode()));
            Assert.That(WorkoutPlanFixtures.Drill(), Is.Not.EqualTo(WorkoutPlanFixtures.Drill(seconds: 61)));
        });
    }

    [Test]
    public void Equality_DifferentOrder_IsNotEqual()
    {
        var a = new DrillPlan("d", WorkoutObjective.Technique, DrillExecutionMode.IndividualCommands, [WorkoutPlanFixtures.Jab(), WorkoutPlanFixtures.Cross()], TimeSpan.FromSeconds(30), TimeSpan.Zero);
        var b = new DrillPlan("d", WorkoutObjective.Technique, DrillExecutionMode.IndividualCommands, [WorkoutPlanFixtures.Cross(), WorkoutPlanFixtures.Jab()], TimeSpan.FromSeconds(30), TimeSpan.Zero);

        Assert.That(a, Is.Not.EqualTo(b));
    }

    [Test]
    public void CoachPaced_RequiresRepeatInterval() =>
        Assert.Throws<DomainValidationException>(() => new DrillPlan("d", WorkoutObjective.Technique, DrillExecutionMode.CoachPacedRepetition, [WorkoutPlanFixtures.Jab()], TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(1)));

    [Test]
    public void OtherModes_RejectRepeatInterval() =>
        Assert.Throws<DomainValidationException>(() => new DrillPlan("d", WorkoutObjective.Technique, DrillExecutionMode.TimedSelfPacedRepetition, [WorkoutPlanFixtures.Jab()], TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(5)));

    [Test]
    public void CalledCombination_RequiresPerformTime() =>
        Assert.Throws<DomainValidationException>(() => Called(performTime: null));

    [Test]
    public void CalledCombination_KeepsPerformTimeAndComparesIt() =>
        Assert.Multiple(() =>
        {
            Assert.That(Called(TimeSpan.FromSeconds(4)).PerformTime, Is.EqualTo(TimeSpan.FromSeconds(4)));
            Assert.That(Called(TimeSpan.FromSeconds(4)), Is.EqualTo(Called(TimeSpan.FromSeconds(4))));
            Assert.That(Called(TimeSpan.FromSeconds(4)), Is.Not.EqualTo(Called(TimeSpan.FromSeconds(5))));
        });

    [TestCase(0)]
    [TestCase(-1)]
    public void CalledCombination_RejectsAPerformTimeThatIsNotPositive(int seconds) =>
        Assert.Throws<DomainValidationException>(() => Called(TimeSpan.FromSeconds(seconds)));

    [Test]
    public void OtherModes_RejectPerformTime() =>
        Assert.Throws<DomainValidationException>(() => new DrillPlan("d", WorkoutObjective.Technique, DrillExecutionMode.TimedSelfPacedRepetition, [WorkoutPlanFixtures.Jab()], TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(1), performTime: TimeSpan.FromSeconds(5)));

    private static DrillPlan Called(TimeSpan? performTime) =>
        new("d", WorkoutObjective.Technique, DrillExecutionMode.CalledCombination, [WorkoutPlanFixtures.Jab()], TimeSpan.FromSeconds(6), TimeSpan.FromMilliseconds(450), performTime: performTime);

    [Test]
    public void Constructor_InvalidInputs_Throw()
    {
        var t = new[] { WorkoutPlanFixtures.Jab() };
        Assert.Multiple(() =>
        {
            Assert.Throws<DomainValidationException>(() => new DrillPlan(" ", WorkoutObjective.Technique, DrillExecutionMode.IndividualCommands, t, TimeSpan.FromSeconds(5), TimeSpan.Zero));
            Assert.Throws<DomainValidationException>(() => new DrillPlan("d", WorkoutObjective.Technique, DrillExecutionMode.IndividualCommands, [], TimeSpan.FromSeconds(5), TimeSpan.Zero));
            Assert.Throws<DomainValidationException>(() => new DrillPlan("d", WorkoutObjective.Technique, DrillExecutionMode.IndividualCommands, null!, TimeSpan.FromSeconds(5), TimeSpan.Zero));
            Assert.Throws<DomainValidationException>(() => new DrillPlan("d", WorkoutObjective.Technique, DrillExecutionMode.IndividualCommands, [null!], TimeSpan.FromSeconds(5), TimeSpan.Zero));
            Assert.Throws<DomainValidationException>(() => new DrillPlan("d", WorkoutObjective.Technique, DrillExecutionMode.IndividualCommands, t, TimeSpan.Zero, TimeSpan.Zero));
            Assert.Throws<DomainValidationException>(() => new DrillPlan("d", WorkoutObjective.Technique, DrillExecutionMode.IndividualCommands, t, TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(6)));
            Assert.Throws<DomainValidationException>(() => new DrillPlan("d", (WorkoutObjective)0, DrillExecutionMode.IndividualCommands, t, TimeSpan.FromSeconds(5), TimeSpan.Zero));
            Assert.Throws<DomainValidationException>(() => new DrillPlan("d", WorkoutObjective.Technique, (DrillExecutionMode)0, t, TimeSpan.FromSeconds(5), TimeSpan.Zero));
        });
    }
}
