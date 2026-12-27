using Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Execution;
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
        var values = Enumerable.Range(PureVoiceSpeed.MinimumPercent,
                (PureVoiceSpeed.MaximumPercent - PureVoiceSpeed.MinimumPercent) / PureVoiceSpeed.StepPercent + 1)
            .Select(index => PureWorkoutTempo.CalculatePercent(100, PerformanceTimeMultiplier.DefaultPercent,
                PureCommandSpacing.DefaultMilliseconds, PureVoiceSpeed.MinimumPercent + (index * PureVoiceSpeed.StepPercent)))
            .ToArray();

        Assert.That(values, Is.Ordered.Ascending);
    }

    [Test]
    public void FasterPerformanceAndShorterAnnouncementGapsRaiseTempo()
    {
        var defaults = PureWorkoutTempo.CalculatePercent(100, 100, PureCommandSpacing.DefaultMilliseconds, PureVoiceSpeed.DefaultPercent);
        var fasterFineTune = PureWorkoutTempo.CalculatePercent(100, 50, 0, PureVoiceSpeed.MaximumPercent);

        Assert.That(fasterFineTune, Is.GreaterThan(defaults));
    }

    [Test]
    public void OverallTempoSliderFindsPaceThatMatchesTheRequestedValue()
    {
        var pace = PureWorkoutTempo.FindPacePercent(130, 100, 250, PureVoiceSpeed.DefaultPercent);

        Assert.That(Math.Abs(PureWorkoutTempo.CalculatePercent(pace, 100, 250, PureVoiceSpeed.DefaultPercent) - 130), Is.LessThanOrEqualTo(1));
    }

    [Test]
    public void OverallTempoSliderKeepsFixedBoundsAsVoiceSpeedChanges()
    {
        var slowerVoice = PureWorkoutTempo.CalculatePercent(100, 100, 250, PureVoiceSpeed.MinimumPercent);
        var fasterVoice = PureWorkoutTempo.CalculatePercent(100, 100, 250, PureVoiceSpeed.MaximumPercent);

        Assert.Multiple(() =>
        {
            Assert.That(PureWorkoutTempo.MinimumSliderTempoPercent, Is.EqualTo(10));
            Assert.That(PureWorkoutTempo.MaximumSliderTempoPercent, Is.EqualTo(500));
            Assert.That(fasterVoice, Is.GreaterThanOrEqualTo(slowerVoice));
        });
    }
}
