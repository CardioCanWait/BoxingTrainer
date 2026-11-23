using Ccw.Sports.BoxingTrainer.Primitives.Features.Customization;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Customization;

/// <summary>The values and positions of the timer-style picker on the customize screen.</summary>
[TestFixture]
public sealed class PureWheelPickerTests
{
    private static WheelPickerSpec RoundLength => PureWheelPicker.ForDuration(PureCustomWorkoutRequest.MinRoundSeconds, PureCustomWorkoutRequest.MaxRoundSeconds, PureCustomWorkoutRequest.RoundStepSeconds);

    private static WheelPickerSpec Rest => PureWheelPicker.ForDuration(PureCustomWorkoutRequest.MinRestSeconds, PureCustomWorkoutRequest.MaxRestSeconds, PureCustomWorkoutRequest.RestStepSeconds);

    [Test]
    public void ForDuration_OffersMinutesUpToTheMaximumAndSecondsOnTheStepGrid()
    {
        Assert.That(RoundLength.Primary, Is.EqualTo(Enumerable.Range(0, 11)));
        Assert.That(RoundLength.Secondary, Is.EqualTo(new[] { 0, 10, 20, 30, 40, 50 }));
        Assert.That(Rest.Primary, Is.EqualTo(new[] { 0, 1, 2 }));
        Assert.That(Rest.Secondary, Is.EqualTo(Enumerable.Range(0, 12).Select(i => i * 5)));
    }

    [Test]
    public void ForCount_OffersTheWholeNumbersAndNoSecondWheel()
    {
        var rounds = PureWheelPicker.ForCount(PureCustomWorkoutRequest.MinRounds, PureCustomWorkoutRequest.MaxRounds);

        Assert.That(rounds.Primary, Is.EqualTo(Enumerable.Range(1, 12)));
        Assert.That(rounds.Secondary, Is.Empty);
    }

    [TestCase(150, 2, 3)]
    [TestCase(30, 0, 3)]
    [TestCase(600, 10, 0)]
    [TestCase(154, 2, 3)]
    public void IndexesOf_PutsTheCurrentDurationOnTheWheels(int seconds, int minutesIndex, int secondsIndex) =>
        Assert.That(PureWheelPicker.IndexesOf(RoundLength, seconds), Is.EqualTo((minutesIndex, secondsIndex)));

    [TestCase(2, 3, 150)]
    [TestCase(0, 0, 30)]
    [TestCase(10, 5, 600)]
    [TestCase(10, 0, 600)]
    [TestCase(99, 99, 600)]
    public void Compose_MakesAGridValueInsideTheRange(int minutesIndex, int secondsIndex, int expected) =>
        Assert.That(PureWheelPicker.Compose(RoundLength, minutesIndex, secondsIndex), Is.EqualTo(expected));

    [Test]
    public void Compose_ForRest_NeverReturnsLessThanTheMinimum() =>
        Assert.That(PureWheelPicker.Compose(Rest, 0, 0), Is.EqualTo(PureCustomWorkoutRequest.MinRestSeconds));

    [Test]
    public void IndexesOfAndCompose_AreInverseForEveryOfferedRest()
    {
        for (var seconds = PureCustomWorkoutRequest.MinRestSeconds; seconds <= PureCustomWorkoutRequest.MaxRestSeconds; seconds += PureCustomWorkoutRequest.RestStepSeconds)
        {
            var (primary, secondary) = PureWheelPicker.IndexesOf(Rest, seconds);
            Assert.That(PureWheelPicker.Compose(Rest, primary, secondary), Is.EqualTo(seconds));
        }
    }

    [Test]
    public void Rounds_AreReturnedAsTheChosenNumber()
    {
        var rounds = PureWheelPicker.ForCount(1, 12);

        Assert.That(PureWheelPicker.IndexesOf(rounds, 5), Is.EqualTo((4, 0)));
        Assert.That(PureWheelPicker.Compose(rounds, 4, 0), Is.EqualTo(5));
    }

    [Test]
    public void Builders_RejectInvalidArguments()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => PureWheelPicker.ForCount(5, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => PureWheelPicker.ForDuration(30, 600, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => PureWheelPicker.ForDuration(30, 600, 7));
        Assert.Throws<ArgumentOutOfRangeException>(() => PureWheelPicker.ForDuration(600, 30, 10));
    }
}
