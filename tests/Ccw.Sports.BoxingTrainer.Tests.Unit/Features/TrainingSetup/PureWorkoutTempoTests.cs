using Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Execution;
using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.TrainingSetup;

/// <summary>Checks tempo against the workout's four-strike performance, announcement and speech model.</summary>
[TestFixture]
public sealed class PureWorkoutTempoTests
{
    [Test]
    public void Defaults_ShowNormalTempo()
    {
        Assert.That(PureWorkoutTempo.CalculatePercent(100, PerformanceTimeMultiplier.DefaultPercent,
            PureCommandSpacing.DefaultMilliseconds, PureVoiceSpeed.DefaultPercent), Is.EqualTo(100));
    }

    [Test]
    public void FasterVoiceSpeed_NeverLowersTheDisplayedTempo()
    {
        var values = Enumerable.Range(0,
                (PureVoiceSpeed.MaximumPercent - PureVoiceSpeed.MinimumPercent) / PureVoiceSpeed.StepPercent + 1)
            .Select(index => PureWorkoutTempo.CalculatePercent(100, PerformanceTimeMultiplier.DefaultPercent,
                PureCommandSpacing.DefaultMilliseconds, PureVoiceSpeed.MinimumPercent + (index * PureVoiceSpeed.StepPercent)))
            .ToArray();

        Assert.That(values, Is.Ordered.Ascending);
        Assert.That(values[^1], Is.GreaterThan(values[0]));
    }

    [TestCase(60, 0, PerformanceTimeMultiplier.MinimumPercent)]
    [TestCase(100, 250, PerformanceTimeMultiplier.DefaultPercent)]
    [TestCase(180, 0, PerformanceTimeMultiplier.MaximumPercent)]
    [TestCase(500, 1000, PerformanceTimeMultiplier.MaximumPercent)]
    public void FasterVoiceSpeed_NeverLowersTempoAcrossPacesAndTimingBounds(int pace, int spacing, int multiplier)
    {
        var values = Enumerable.Range(0,
                (PureVoiceSpeed.MaximumPercent - PureVoiceSpeed.MinimumPercent) / PureVoiceSpeed.StepPercent + 1)
            .Select(index => PureWorkoutTempo.CalculatePercent(pace, multiplier, spacing,
                PureVoiceSpeed.MinimumPercent + (index * PureVoiceSpeed.StepPercent)))
            .ToArray();

        Assert.That(values, Is.Ordered.Ascending);
        Assert.That(values[^1], Is.GreaterThanOrEqualTo(values[0]));
    }

    [Test]
    public void VoiceSpeedAtFasterPaces_RespectsTheEstablishedPlaybackCap()
    {
        Assert.That(PureSpeechSpeed.Commands(500, PureVoiceSpeed.MaximumPercent), Is.EqualTo(PureSpeechSpeed.FastestWithVoiceSpeed));
    }

    [Test]
    public void FasterPerformanceAndShorterAnnouncementGapsRaiseTempo()
    {
        var defaults = PureWorkoutTempo.CalculatePercent(100, 100, PureCommandSpacing.DefaultMilliseconds, PureVoiceSpeed.DefaultPercent);
        var fasterFineTune = PureWorkoutTempo.CalculatePercent(100, 50, 0, PureVoiceSpeed.MaximumPercent);

        Assert.That(fasterFineTune, Is.GreaterThan(defaults));
    }

    [Test]
    public void CombinationPerformanceGrowsWithStrikeCountAndSlowerTechniques()
    {
        var jab = TechniqueCatalog.Default.Get("jab");
        var cross = TechniqueCatalog.Default.Get("cross");
        var kick = TechniqueCatalog.Default.Get("rear-low-kick");
        var twoStrikes = PureCommandSchedule.CombinationPerformWait([jab, cross], SkillLevel.Beginner, 100, 100);
        var threeStrikes = PureCommandSchedule.CombinationPerformWait([jab, cross, jab], SkillLevel.Beginner, 100, 100);
        var threeWithKick = PureCommandSchedule.CombinationPerformWait([kick, cross, jab], SkillLevel.Beginner, 100, 100);

        Assert.Multiple(() =>
        {
            Assert.That(threeStrikes, Is.GreaterThan(twoStrikes));
            Assert.That(threeWithKick, Is.GreaterThan(threeStrikes));
        });
    }

    [Test]
    public void OverallTempoSliderFindsPaceThatMatchesTheRequestedValue()
    {
        var pace = PureWorkoutTempo.FindPacePercent(130, 100, 250, PureVoiceSpeed.DefaultPercent);

        Assert.That(Math.Abs(PureWorkoutTempo.CalculatePercent(pace, 100, 250, PureVoiceSpeed.DefaultPercent) - 130), Is.LessThanOrEqualTo(1));
    }

    [Test]
    public void OverallTempoSliderBoundsMatchTheReachablePaceRange()
    {
        var slowerVoice = PureWorkoutTempo.CalculatePercent(100, 100, 250, PureVoiceSpeed.MinimumPercent);
        var fasterVoice = PureWorkoutTempo.CalculatePercent(100, 100, 250, PureVoiceSpeed.MaximumPercent);
        var minimum = PureWorkoutTempo.MinimumReachablePercent(100, 250, PureVoiceSpeed.DefaultPercent);
        var maximum = PureWorkoutTempo.MaximumReachablePercent(100, 250, PureVoiceSpeed.DefaultPercent);

        Assert.Multiple(() =>
        {
            Assert.That(minimum, Is.EqualTo(PureWorkoutTempo.CalculatePercent(PaceAdjustment.MinPacePercent, 100, 250, PureVoiceSpeed.DefaultPercent)));
            Assert.That(maximum, Is.EqualTo(PureWorkoutTempo.CalculatePercent(PureWorkoutTempo.MaximumSliderPacePercent, 100, 250, PureVoiceSpeed.DefaultPercent)));
            Assert.That(fasterVoice, Is.GreaterThanOrEqualTo(slowerVoice));
            Assert.That(PureWorkoutTempo.CalculatePercent(PureWorkoutTempo.FindPacePercent(minimum - 50, 100, 250, PureVoiceSpeed.DefaultPercent),
                100, 250, PureVoiceSpeed.DefaultPercent), Is.EqualTo(minimum));
            Assert.That(PureWorkoutTempo.CalculatePercent(PureWorkoutTempo.FindPacePercent(maximum + 50, 100, 250, PureVoiceSpeed.DefaultPercent),
                100, 250, PureVoiceSpeed.DefaultPercent), Is.EqualTo(maximum));
        });
    }
}
