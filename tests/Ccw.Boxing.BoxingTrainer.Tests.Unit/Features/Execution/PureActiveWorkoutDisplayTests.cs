using Ccw.Boxing.BoxingTrainer.Domain.Workouts;
using Ccw.Boxing.BoxingTrainer.Primitives.Features.Execution;
using Ccw.Boxing.BoxingTrainer.Tests.Unit.Features.Workouts;
using NUnit.Framework;

namespace Ccw.Boxing.BoxingTrainer.Tests.Unit.Features.Execution;

/// <summary>Formatting rules of the active workout screen.</summary>
[TestFixture]
public sealed class PureActiveWorkoutDisplayTests
{
    [TestCase(0, "0:00")]
    [TestCase(-5, "0:00")]
    [TestCase(0.2, "0:01")]
    [TestCase(59.01, "1:00")]
    [TestCase(185, "3:05")]
    [TestCase(3600, "60:00")]
    public void FormatClock_RoundsPartialSecondsUp(double seconds, string expected) =>
        Assert.That(PureActiveWorkoutDisplay.FormatClock(TimeSpan.FromSeconds(seconds)), Is.EqualTo(expected));

    [Test]
    public void Remaining_NeverGoesNegative()
    {
        Assert.That(PureActiveWorkoutDisplay.Remaining(TimeSpan.FromSeconds(4), TimeSpan.FromSeconds(10)), Is.EqualTo(TimeSpan.FromSeconds(6)));
        Assert.That(PureActiveWorkoutDisplay.Remaining(TimeSpan.FromSeconds(12), TimeSpan.FromSeconds(10)), Is.EqualTo(TimeSpan.Zero));
    }

    [TestCase(0, 10, 0.0)]
    [TestCase(4, 10, 0.4)]
    [TestCase(10, 10, 1.0)]
    [TestCase(12, 10, 1.0, TestName = "Progress_PastTheEnd_StaysAtOne")]
    [TestCase(-3, 10, 0.0, TestName = "Progress_BeforeTheStart_StaysAtZero")]
    [TestCase(5, 0, 0.0, TestName = "Progress_ZeroDuration_IsZero")]
    [TestCase(5, -2, 0.0, TestName = "Progress_NegativeDuration_IsZero")]
    public void Progress_IsTheElapsedShareOfTheSegmentClampedToZeroAndOne(double elapsedSeconds, double durationSeconds, double expected) =>
        Assert.That(PureActiveWorkoutDisplay.Progress(TimeSpan.FromSeconds(elapsedSeconds), TimeSpan.FromSeconds(durationSeconds)), Is.EqualTo(expected).Within(1e-9));

    [Test]
    public void TryGetRound_CountsOnlyMainRounds()
    {
        var round = WorkoutPlanFixtures.Round("r");
        var plan = WorkoutPlanFixtures.Workout([round, WorkoutPlanFixtures.Round("r2"), WorkoutPlanFixtures.Round("r3")], warmUp: WorkoutPlanFixtures.Round("w"), coolDown: WorkoutPlanFixtures.Round("c"));

        Assert.That(PureActiveWorkoutDisplay.TryGetRound(plan, 0, out _, out _), Is.False, "warm-up");
        Assert.That(PureActiveWorkoutDisplay.TryGetRound(plan, 2, out var number, out var total), Is.True);
        Assert.That((number, total), Is.EqualTo((2, 3)));
        Assert.That(PureActiveWorkoutDisplay.TryGetRound(plan, 4, out _, out _), Is.False, "cooldown");
        Assert.That(PureActiveWorkoutDisplay.TryGetRound(plan, -1, out _, out _), Is.False);
    }

    [Test]
    public void TryGetRound_WithoutWarmUpStartsAtTheFirstBlock()
    {
        var plan = WorkoutPlanFixtures.Workout([WorkoutPlanFixtures.Round("r"), WorkoutPlanFixtures.Round("r2")]);
        Assert.That(PureActiveWorkoutDisplay.TryGetRound(plan, 0, out var number, out var total), Is.True);
        Assert.That((number, total), Is.EqualTo((1, 2)));
    }

    [TestCase("jab", "Jab")]
    [TestCase("rear-low-kick", "Rear low kick")]
    [TestCase("lead_hook", "Lead hook")]
    public void TechniqueLabel_MakesKeysReadable(string id, string expected) =>
        Assert.That(PureActiveWorkoutDisplay.TechniqueLabel(id), Is.EqualTo(expected));

    [Test]
    public void ComboText_JoinsTheTechniquesInOrder()
    {
        var drill = new DrillPlan("d", WorkoutObjective.Technique, DrillExecutionMode.IndividualCommands,
            [new TechniqueCall("jab", TechniqueCategory.Punch), new TechniqueCall("rear-low-kick", TechniqueCategory.Kick)], TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(2));
        Assert.That(PureActiveWorkoutDisplay.ComboText(drill), Is.EqualTo("Jab – Rear low kick"));
    }

    [TestCase(65, PaceTone.Slower)]
    [TestCase(100, PaceTone.Nominal)]
    [TestCase(150, PaceTone.Faster)]
    public void ToneOf_ComparesWithNominal(int percent, PaceTone expected)
    {
        Assert.That(PureActiveWorkoutDisplay.ToneOf(percent), Is.EqualTo(expected));
        Assert.That(PureActiveWorkoutDisplay.PaceText(percent), Is.EqualTo(percent + "%"));
    }
}
