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
    public void Deserialize_GoldenV1Document_IsReadAndUsesStableWireNames()
    {
        const string golden = """
            { "schemaVersion": 1, "profile": { "intensity": 5.5, "pacePercent": 105, "complexity": 3.25,
              "lastIntensityDirection": "raise", "lastPaceDirection": "lower", "lastComplexityDirection": "hold",
              "feedbackCount": 3, "appliedFeedbackEntryIds": ["h1","h2","h3"] } }
            """;

        Assert.That(PureTrainingProfileJson.Deserialize(golden), Is.EqualTo(AdaptationFixtures.Profile()));
        Assert.That(PureTrainingProfileJson.Serialize(AdaptationFixtures.Profile()), Does.Contain("\"lastIntensityDirection\": \"raise\"").And.Contain("\"schemaVersion\": 1"));
    }

    [TestCase("{ definitely not json", UserDataStoreError.Malformed)]
    [TestCase("""{ "profile": {} }""", UserDataStoreError.MissingSchemaVersion)]
    [TestCase("""{ "schemaVersion": 2, "profile": {} }""", UserDataStoreError.UnsupportedSchemaVersion)]
    [TestCase("""{ "schemaVersion": 1 }""", UserDataStoreError.InvalidContent)]
    [TestCase("""{ "schemaVersion": 1, "profile": { "intensity": 4, "pacePercent": 100 } }""", UserDataStoreError.InvalidContent)]
    [TestCase("""{ "schemaVersion": 1, "profile": { "intensity": 99, "pacePercent": 100, "complexity": 2, "lastIntensityDirection": "hold", "lastPaceDirection": "hold", "lastComplexityDirection": "hold", "feedbackCount": 0, "appliedFeedbackEntryIds": [] } }""", UserDataStoreError.InvalidContent)]
    [TestCase("""{ "schemaVersion": 1, "profile": { "intensity": 4, "pacePercent": 100, "complexity": 2, "lastIntensityDirection": "sideways", "lastPaceDirection": "hold", "lastComplexityDirection": "hold", "feedbackCount": 0, "appliedFeedbackEntryIds": [] } }""", UserDataStoreError.InvalidContent)]
    [TestCase("""{ "schemaVersion": 1, "profile": { "intensity": 4, "pacePercent": 100, "complexity": 2, "lastIntensityDirection": "hold", "lastPaceDirection": "hold", "lastComplexityDirection": "hold", "feedbackCount": 0, "appliedFeedbackEntryIds": [null] } }""", UserDataStoreError.InvalidContent)]
    public void Deserialize_BadDocument_FailsWithTypedError(string json, UserDataStoreError expected)
    {
        var ex = Assert.Throws<UserDataStoreException>(() => PureTrainingProfileJson.Deserialize(json));

        Assert.That(ex!.Error, Is.EqualTo(expected));
    }
}
