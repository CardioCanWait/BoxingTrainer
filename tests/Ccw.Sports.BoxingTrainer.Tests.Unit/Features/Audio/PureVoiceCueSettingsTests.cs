using Ccw.Sports.BoxingTrainer.Domain.Audio;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Audio;

/// <summary>Pins how <see cref="PureVoiceCueSettings"/> maps stored text to <see cref="TechniqueCueStyle"/> and back, including the fallback to names.</summary>
[TestFixture]
public sealed class PureVoiceCueSettingsTests
{
    [TestCase("numbers", TechniqueCueStyle.Numbers)]
    [TestCase("names", TechniqueCueStyle.Names)]
    [TestCase(null, TechniqueCueStyle.Names)]
    [TestCase("", TechniqueCueStyle.Names)]
    [TestCase("Numbers", TechniqueCueStyle.Names)]
    [TestCase("garbage", TechniqueCueStyle.Names)]
    public void ParseStyle_KnownValuesAndEverythingElse(string? stored, TechniqueCueStyle expected) =>
        Assert.That(PureVoiceCueSettings.ParseStyle(stored), Is.EqualTo(expected));

    [TestCase(TechniqueCueStyle.Names)]
    [TestCase(TechniqueCueStyle.Numbers)]
    public void ToStoredValue_RoundTrips(TechniqueCueStyle style) =>
        Assert.That(PureVoiceCueSettings.ParseStyle(PureVoiceCueSettings.ToStoredValue(style)), Is.EqualTo(style));

    [Test]
    public void ToStoredValue_UndefinedStyle_Throws() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => PureVoiceCueSettings.ToStoredValue((TechniqueCueStyle)99));
}
