using Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Execution;
using Ccw.Sports.BoxingTrainer.Domain.UserData;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.TrainingSetup;

/// <summary>Checks that overall tempo follows the effective command cycle and maps back to a workout pace.</summary>
[TestFixture]
public sealed class PureWorkoutTempoTests
{
    [Test]
    public void Defaults_ShowNormalTempo()
    {
        Assert.That(PureWorkoutTempo.CalculatePercent(100, CallPause.DefaultBaseMilliseconds, CallPause.DefaultPerStrikeMilliseconds,
            PureCommandSpacing.DefaultMilliseconds, PureVoiceSpeed.DefaultPercent), Is.EqualTo(100));
    }

    [Test]
    public void ShorterPausesAndFasterSpeechRaiseTempo()
    {
        var defaults = PureWorkoutTempo.CalculatePercent(100, 1000, 300, 250, PureVoiceSpeed.DefaultPercent);
        var fasterFineTune = PureWorkoutTempo.CalculatePercent(100, 500, 100, 0, PureVoiceSpeed.MaximumPercent);

        Assert.That(fasterFineTune, Is.GreaterThan(defaults));
    }

    [Test]
    public void OverallTempoSliderFindsPaceThatMatchesTheRequestedValue()
    {
        var pace = PureWorkoutTempo.FindPacePercent(130, 1000, 300, 250, PureVoiceSpeed.DefaultPercent);

        Assert.That(Math.Abs(PureWorkoutTempo.CalculatePercent(pace, 1000, 300, 250, PureVoiceSpeed.DefaultPercent) - 130), Is.LessThanOrEqualTo(1));
    }

    [Test]
    public void OverallTempoSliderClampsTargetsAtItsFinitePaceLimits()
    {
        Assert.That(PureWorkoutTempo.FindPacePercent(int.MaxValue, 1000, 300, 250, PureVoiceSpeed.DefaultPercent),
            Is.EqualTo(PureWorkoutTempo.MaximumSliderPacePercent));
        Assert.That(PureWorkoutTempo.FindPacePercent(int.MinValue, 1000, 300, 250, PureVoiceSpeed.DefaultPercent),
            Is.EqualTo(PaceAdjustment.MinPacePercent));
    }
}
