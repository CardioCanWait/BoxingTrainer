using Ccw.Sports.BoxingTrainer.Primitives.Features.Workouts;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Workouts;

/// <summary>Workout seeds are stable within each UTC day and advance at UTC midnight.</summary>
[TestFixture]
public sealed class PureWorkoutSeedTests
{
    [Test]
    public void SeedForDay_UsesUtcDateRatherThanLocalOffset()
    {
        var beforeUtcMidnight = new DateTimeOffset(2026, 12, 8, 23, 30, 0, TimeSpan.Zero);
        var sameUtcDayWithPositiveOffset = new DateTimeOffset(2026, 12, 9, 0, 30, 0, TimeSpan.FromHours(1));
        var nextUtcDay = new DateTimeOffset(2026, 12, 9, 0, 30, 0, TimeSpan.Zero);

        Assert.That(PureWorkoutSeed.SeedForDay(sameUtcDayWithPositiveOffset), Is.EqualTo(PureWorkoutSeed.SeedForDay(beforeUtcMidnight)));
        Assert.That(PureWorkoutSeed.SeedForDay(nextUtcDay), Is.EqualTo(PureWorkoutSeed.SeedForDay(beforeUtcMidnight) + 1));
    }
}
