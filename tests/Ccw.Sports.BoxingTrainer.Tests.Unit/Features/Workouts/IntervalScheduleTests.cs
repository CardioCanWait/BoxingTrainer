using NUnit.Framework;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Workouts;

[TestFixture]
public sealed class IntervalScheduleTests
{
    [Test]
    public void TotalDuration_CountsRestOnlyBetweenWorkPeriods()
    {
        var schedule = new IntervalSchedule(TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(15), 4);

        Assert.That(schedule.TotalDuration, Is.EqualTo(TimeSpan.FromSeconds(165)));
    }

    [Test]
    public void TotalDuration_SingleRepetition_HasNoRest() =>
        Assert.That(new IntervalSchedule(TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(15), 1).TotalDuration, Is.EqualTo(TimeSpan.FromSeconds(30)));

    [Test]
    public void Constructor_ZeroRest_IsAllowed() =>
        Assert.DoesNotThrow(() => new IntervalSchedule(TimeSpan.FromSeconds(30), TimeSpan.Zero, 2));

    [Test]
    public void Constructor_InvalidValues_Throw()
    {
        Assert.Throws<DomainValidationException>(() => new IntervalSchedule(TimeSpan.Zero, TimeSpan.Zero, 1));
        Assert.Throws<DomainValidationException>(() => new IntervalSchedule(TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(-1), 1));
        Assert.Throws<DomainValidationException>(() => new IntervalSchedule(TimeSpan.FromSeconds(1), TimeSpan.Zero, 0));
    }

    [Test]
    public void Constructor_DurationsBeyondBound_ThrowSoTotalDurationNeverOverflows()
    {
        Assert.Throws<DomainValidationException>(() => new IntervalSchedule(TimeSpan.MaxValue, TimeSpan.Zero, 2));
        Assert.Throws<DomainValidationException>(() => new IntervalSchedule(TimeSpan.FromSeconds(1), TimeSpan.MaxValue, 2));
        Assert.DoesNotThrow(() => _ = new IntervalSchedule(TimeSpan.FromHours(24), TimeSpan.FromHours(24), 1000).TotalDuration);
    }

    [Test]
    public void Constructor_SubMillisecondDuration_Throws() =>
        Assert.Throws<DomainValidationException>(() => new IntervalSchedule(TimeSpan.FromTicks(TimeSpan.TicksPerMillisecond + 1), TimeSpan.Zero, 1));

    [Test]
    public void Equality_IsStructural() =>
        Assert.That(new IntervalSchedule(TimeSpan.FromSeconds(1), TimeSpan.Zero, 2), Is.EqualTo(new IntervalSchedule(TimeSpan.FromSeconds(1), TimeSpan.Zero, 2)));
}
