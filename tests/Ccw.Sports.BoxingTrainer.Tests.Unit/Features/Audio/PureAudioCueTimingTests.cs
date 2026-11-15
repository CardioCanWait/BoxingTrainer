using Ccw.Sports.BoxingTrainer.Domain.Audio;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;
using NUnit.Framework;
using static Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Audio.AudioTestManifests;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Audio;

[TestFixture]
public sealed class PureAudioCueTimingTests
{
    [Test]
    public void TryMeasure_ConcatenatesFragmentsEndToEnd()
    {
        var ok = PureAudioCueTiming.TryMeasure([Technique("jab"), Technique("cross"), Technique("hook")], Basic(), out var timing, out var missing);

        Assert.Multiple(() =>
        {
            Assert.That(ok, Is.True);
            Assert.That(missing, Is.Empty);
            Assert.That(timing.Placements.Select(p => p.Offset.TotalMilliseconds), Is.EqualTo(new[] { 0d, 400d, 900d }));
            Assert.That(timing.TotalDuration, Is.EqualTo(TimeSpan.FromMilliseconds(1500)));
            Assert.That(timing.SpeechStart, Is.EqualTo(TimeSpan.FromMilliseconds(50)));
            Assert.That(timing.SpeechEnd, Is.EqualTo(TimeSpan.FromMilliseconds(1400)));
        });
    }

    [Test]
    public void TryMeasure_RepeatedFragment_IsPlacedEachTime()
    {
        PureAudioCueTiming.TryMeasure([Technique("jab"), Technique("jab")], Basic(), out var timing, out _);

        Assert.That(timing.Placements.Select(p => p.Offset.TotalMilliseconds), Is.EqualTo(new[] { 0d, 400d }));
    }

    [Test]
    public void TryMeasure_MissingFragments_AreReportedDistinct()
    {
        var ok = PureAudioCueTiming.TryMeasure([Technique("jab"), Technique("uppercut"), Technique("uppercut"), Technique("kick")], Basic(), out _, out var missing);

        Assert.Multiple(() =>
        {
            Assert.That(ok, Is.False);
            Assert.That(missing, Is.EqualTo(new[] { Technique("uppercut"), Technique("kick") }));
        });
    }

    [Test]
    public void TryMeasure_EmptyCue_Throws()
    {
        Assert.Throws<ArgumentException>(() => PureAudioCueTiming.TryMeasure([], Basic(), out _, out _));
    }

    [Test]
    public void CueTiming_NullPlacement_Throws() =>
        Assert.Throws<ArgumentException>(() => new AudioCueTiming([null!]));
}
