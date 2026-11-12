using Ccw.Boxing.BoxingTrainer.Domain.Adaptation;
using Ccw.Boxing.BoxingTrainer.Domain.Workouts;
using NUnit.Framework;

namespace Ccw.Boxing.BoxingTrainer.Tests.Unit.Features.Adaptation;

[TestFixture]
public sealed class AdaptationProfileTests
{
    [Test]
    public void Starter_IsModerateAndHasNoHistory()
    {
        var starter = AdaptationProfile.Starter;

        Assert.That(starter.Intensity, Is.EqualTo(4));
        Assert.That(starter.PacePercent, Is.EqualTo(100));
        Assert.That(starter.Complexity, Is.EqualTo(2));
        Assert.That(starter.FeedbackCount, Is.EqualTo(0));
        Assert.That(starter.AppliedFeedbackEntryIds, Is.Empty);
    }

    [TestCase(0.99, 100, 2)]
    [TestCase(10.01, 100, 2)]
    [TestCase(4, 69.9, 2)]
    [TestCase(4, 130.1, 2)]
    [TestCase(4, 100, 0)]
    [TestCase(4, 100, 11)]
    [TestCase(double.NaN, 100, 2)]
    [TestCase(4, double.PositiveInfinity, 2)]
    public void Constructor_DialOutsideRange_Throws(double intensity, double pace, double complexity) =>
        Assert.Throws<DomainValidationException>(() => new AdaptationProfile(intensity, pace, complexity));

    [Test]
    public void Constructor_RoundsDialsToTwoDecimals()
    {
        var profile = new AdaptationProfile(4.123456, 100.005, 2.999);

        Assert.That(profile.Intensity, Is.EqualTo(4.12));
        Assert.That(profile.PacePercent, Is.EqualTo(100.01));
        Assert.That(profile.Complexity, Is.EqualTo(3));
    }

    [Test]
    public void Constructor_InvalidBookkeeping_Throws()
    {
        Assert.Throws<DomainValidationException>(() => new AdaptationProfile(4, 100, 2, feedbackCount: -1));
        Assert.Throws<DomainValidationException>(() => new AdaptationProfile(4, 100, 2, appliedFeedbackEntryIds: [" "]));
        Assert.Throws<DomainValidationException>(() => new AdaptationProfile(4, 100, 2, lastIntensityDirection: (AdaptationDirection)7));
    }

    [Test]
    public void Equality_IsStructural() =>
        Assert.That(
            new AdaptationProfile(5, 105, 3, feedbackCount: 2, appliedFeedbackEntryIds: ["a"]),
            Is.EqualTo(new AdaptationProfile(5, 105, 3, feedbackCount: 2, appliedFeedbackEntryIds: ["a"])));

    [Test]
    public void Constructor_NormalizesAppliedIds_TrimsDistinctAndKeepsNewest()
    {
        var many = Enumerable.Range(0, 60).Select(i => $" id{i} ").Append("id59").ToList();

        var profile = new AdaptationProfile(4, 100, 2, appliedFeedbackEntryIds: many);

        Assert.That(profile.AppliedFeedbackEntryIds, Has.Length.EqualTo(AdaptationProfile.MaxRememberedFeedbackEntries));
        Assert.That(profile.AppliedFeedbackEntryIds[^1], Is.EqualTo("id59"));
        Assert.That(profile.HasApplied("id10"), Is.True);
        Assert.That(profile.HasApplied("id9"), Is.False);
    }
}
