using Ccw.Sports.BoxingTrainer.Domain.Adaptation;
using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Adaptation;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Adaptation;

[TestFixture]
public sealed class PureTrainingProfileJsonTests
{
    [Test]
    public void RoundTrip_PreservesEveryField()
    {
        var profile = AdaptationFixtures.Profile();

        Assert.That(PureTrainingProfileJson.Deserialize(PureTrainingProfileJson.Serialize(profile)), Is.EqualTo(profile));
    }

    [Test]
    public void RoundTrip_StarterProfile() =>
        Assert.That(PureTrainingProfileJson.Deserialize(PureTrainingProfileJson.Serialize(AdaptationProfile.Starter)), Is.EqualTo(AdaptationProfile.Starter));

    [Test]
    public void Deserialize_GoldenV2Document_IsReadAndUsesStableWireNames()
    {
        const string golden = """
            { "schemaVersion": 2, "profile": { "pacePercent": 90, "comboLengthStep": -1, "appliedFeedbackEntryIds": ["h1","h2","h3"] } }
            """;

        Assert.That(PureTrainingProfileJson.Deserialize(golden), Is.EqualTo(AdaptationFixtures.Profile()));
        Assert.That(PureTrainingProfileJson.Serialize(AdaptationFixtures.Profile()), Does.Contain("\"comboLengthStep\": -1").And.Contain("\"schemaVersion\": 2"));
    }

    [Test]
    public void Deserialize_V1Document_StartsFromNormalSettingsAndKeepsWhatWasAnswered()
    {
        const string v1 = """
            { "schemaVersion": 1, "profile": { "intensity": 5.5, "pacePercent": 105, "complexity": 3.25,
              "lastIntensityDirection": "raise", "lastPaceDirection": "lower", "lastComplexityDirection": "hold",
              "feedbackCount": 3, "appliedFeedbackEntryIds": ["h1","h2","h3"] } }
            """;

        Assert.That(PureTrainingProfileJson.Deserialize(v1), Is.EqualTo(new AdaptationProfile(100, 0, ["h1", "h2", "h3"])));
    }

    [TestCase("{ definitely not json", UserDataStoreError.Malformed)]
    [TestCase("""{ "profile": {} }""", UserDataStoreError.MissingSchemaVersion)]
    [TestCase("""{ "schemaVersion": 3, "profile": {} }""", UserDataStoreError.UnsupportedSchemaVersion)]
    [TestCase("""{ "schemaVersion": 1 }""", UserDataStoreError.InvalidContent)]
    [TestCase("""{ "schemaVersion": 2 }""", UserDataStoreError.InvalidContent)]
    [TestCase("""{ "schemaVersion": 2, "profile": { "pacePercent": 100 } }""", UserDataStoreError.InvalidContent)]
    [TestCase("""{ "schemaVersion": 2, "profile": { "pacePercent": 5, "comboLengthStep": 0, "appliedFeedbackEntryIds": [] } }""", UserDataStoreError.InvalidContent)]
    [TestCase("""{ "schemaVersion": 2, "profile": { "pacePercent": 100, "comboLengthStep": 0, "appliedFeedbackEntryIds": [null] } }""", UserDataStoreError.InvalidContent)]
    public void Deserialize_BadDocument_FailsWithTypedError(string json, UserDataStoreError expected)
    {
        var ex = Assert.Throws<UserDataStoreException>(() => PureTrainingProfileJson.Deserialize(json));

        Assert.That(ex!.Error, Is.EqualTo(expected));
    }
}
