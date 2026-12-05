using System.Globalization;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Execution;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Workouts;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Execution;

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

    [TestCase(60, PaceTone.Slower, "0.6×")]
    [TestCase(100, PaceTone.Nominal, "1.0×")]
    [TestCase(140, PaceTone.Faster, "1.4×")]
    [TestCase(1000, PaceTone.Faster, "10.0×")]
    public void ToneOf_ComparesWithNominal(int percent, PaceTone expected, string text)
    {
        Assert.That(PureActiveWorkoutDisplay.ToneOf(percent), Is.EqualTo(expected));
        Assert.That(PureActiveWorkoutDisplay.PaceText(percent, CultureInfo.InvariantCulture), Is.EqualTo(text));
    }

    [Test]
    public void PaceText_UsesTheDecimalSeparatorOfTheCulture() =>
        Assert.That(PureActiveWorkoutDisplay.PaceText(120, CultureInfo.GetCultureInfo("pl-PL")), Is.EqualTo("1,2×"));
}
