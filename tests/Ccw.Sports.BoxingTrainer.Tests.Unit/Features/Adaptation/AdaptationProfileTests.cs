using Ccw.Sports.BoxingTrainer.Domain.Adaptation;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Adaptation;

[TestFixture]
public sealed class AdaptationProfileTests
{
    [Test]
    public void Starter_IsTheNormalPaceAndNormalCombinations()
    {
        var starter = AdaptationProfile.Starter;

        Assert.That((starter.PacePercent, starter.ComboLengthStep), Is.EqualTo((100, 0)));
        Assert.That(starter.AppliedFeedbackEntryIds, Is.Empty);
    }

    [TestCase(19, 0)]
    [TestCase(100, 2)]
    [TestCase(100, -2)]
    public void Constructor_SettingOutsideRange_Throws(int pace, int comboStep) =>
        Assert.Throws<DomainValidationException>(() => new AdaptationProfile(pace, comboStep));

    [Test]
    public void Constructor_BlankAppliedId_Throws() =>
        Assert.Throws<DomainValidationException>(() => new AdaptationProfile(100, 0, [" "]));

    [Test]
    public void Equality_IsStructural() =>
        Assert.That(new AdaptationProfile(110, 1, ["a"]), Is.EqualTo(new AdaptationProfile(110, 1, ["a"])));

    [Test]
    public void Constructor_NormalizesAppliedIds_TrimsDistinctAndKeepsNewest()
    {
        var many = Enumerable.Range(0, 60).Select(i => $" id{i} ").Append("id59").ToList();

        var profile = new AdaptationProfile(100, 0, many);

        Assert.That(profile.AppliedFeedbackEntryIds, Has.Length.EqualTo(AdaptationProfile.MaxRememberedFeedbackEntries));
        Assert.That(profile.AppliedFeedbackEntryIds[^1], Is.EqualTo("id59"));
        Assert.That(profile.HasApplied("id10"), Is.True);
        Assert.That(profile.HasApplied("id9"), Is.False);
    }
}
