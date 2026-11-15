using System.Text.Json;
using Ccw.Sports.BoxingTrainer.Domain.Adaptation;
using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Primitives.Features.UserData;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Adaptation;

/// <summary>
/// Versioned JSON contract for <see cref="AdaptationProfile"/>. Same scheme as the other user-data documents: <c>schemaVersion</c> is read first and
/// dispatched to the matching reader; malformed, unversioned, unsupported or invariant-violating documents fail with <see cref="UserDataStoreException"/>
/// instead of being guessed at.
/// </summary>
public static class PureTrainingProfileJson
{
    /// <summary>The schema version written by <see cref="Serialize"/>.</summary>
    public const int CurrentSchemaVersion = 1;

    /// <summary>Serializes <paramref name="profile"/> as a schema-version-1 JSON document.</summary>
    public static string Serialize(AdaptationProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);
        var document = new TrainingProfileDocumentV1
        {
            SchemaVersion = CurrentSchemaVersion,
            Profile = new TrainingProfileDtoV1
            {
                Intensity = profile.Intensity,
                PacePercent = profile.PacePercent,
                Complexity = profile.Complexity,
                LastIntensityDirection = PureAdaptationWireNames.ToWire(profile.LastIntensityDirection),
                LastPaceDirection = PureAdaptationWireNames.ToWire(profile.LastPaceDirection),
                LastComplexityDirection = PureAdaptationWireNames.ToWire(profile.LastComplexityDirection),
                FeedbackCount = profile.FeedbackCount,
                AppliedFeedbackEntryIds = [.. profile.AppliedFeedbackEntryIds],
            },
        };

        return JsonSerializer.Serialize(document, AdaptationJsonContext.Default.TrainingProfileDocumentV1);
    }

    /// <summary>Reads a profile from JSON of any supported schema version.</summary>
    /// <exception cref="UserDataStoreException">The text is malformed, has no or an unsupported schema version, or violates the domain invariants.</exception>
    public static AdaptationProfile Deserialize(string json) =>
        PureUserDataJsonReader.Read(json, version => version switch
        {
            1 => FromV1(JsonSerializer.Deserialize(json, AdaptationJsonContext.Default.TrainingProfileDocumentV1)
                ?? throw new UserDataStoreException(UserDataStoreError.Malformed, "The document is empty.")),
            _ => throw PureUserDataJsonReader.UnsupportedVersion(version, CurrentSchemaVersion),
        });

    private static AdaptationProfile FromV1(TrainingProfileDocumentV1 document)
    {
        var p = document.Profile ?? throw PureUserDataJsonReader.Missing("profile");
        return new AdaptationProfile(
            p.Intensity ?? throw PureUserDataJsonReader.Missing("profile.intensity"),
            p.PacePercent ?? throw PureUserDataJsonReader.Missing("profile.pacePercent"),
            p.Complexity ?? throw PureUserDataJsonReader.Missing("profile.complexity"),
            PureAdaptationWireNames.ParseDirection(p.LastIntensityDirection),
            PureAdaptationWireNames.ParseDirection(p.LastPaceDirection),
            PureAdaptationWireNames.ParseDirection(p.LastComplexityDirection),
            p.FeedbackCount ?? throw PureUserDataJsonReader.Missing("profile.feedbackCount"),
            PureUserDataJsonReader.Items(p.AppliedFeedbackEntryIds, "profile.appliedFeedbackEntryIds"));
    }
}
