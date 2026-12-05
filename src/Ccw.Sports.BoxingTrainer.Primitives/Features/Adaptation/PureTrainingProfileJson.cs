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
    public const int CurrentSchemaVersion = 2;

    /// <summary>Serializes <paramref name="profile"/> as a JSON document of the current schema version.</summary>
    public static string Serialize(AdaptationProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);
        var document = new TrainingProfileDocumentV2
        {
            SchemaVersion = CurrentSchemaVersion,
            Profile = new TrainingProfileDtoV2
            {
                PacePercent = profile.PacePercent,
                ComboLengthStep = profile.ComboLengthStep,
                AppliedFeedbackEntryIds = [.. profile.AppliedFeedbackEntryIds],
            },
        };

        return JsonSerializer.Serialize(document, AdaptationJsonContext.Default.TrainingProfileDocumentV2);
    }

    /// <summary>Reads a profile from JSON of any supported schema version.</summary>
    /// <exception cref="UserDataStoreException">The text is malformed, has no or an unsupported schema version, or violates the domain invariants.</exception>
    public static AdaptationProfile Deserialize(string json) =>
        PureUserDataJsonReader.Read(json, version => version switch
        {
            1 => FromV1(JsonSerializer.Deserialize(json, AdaptationJsonContext.Default.TrainingProfileDocumentV1)
                ?? throw new UserDataStoreException(UserDataStoreError.Malformed, "The document is empty.")),
            2 => FromV2(JsonSerializer.Deserialize(json, AdaptationJsonContext.Default.TrainingProfileDocumentV2)
                ?? throw new UserDataStoreException(UserDataStoreError.Malformed, "The document is empty.")),
            _ => throw PureUserDataJsonReader.UnsupportedVersion(version, CurrentSchemaVersion),
        });

    // The version-1 dials were on another scale and never reached a workout, so such a user starts from the normal settings; only what was already answered is kept.
    private static AdaptationProfile FromV1(TrainingProfileDocumentV1 document)
    {
        var p = document.Profile ?? throw PureUserDataJsonReader.Missing("profile");
        return new AdaptationProfile(
            AdaptationProfile.Starter.PacePercent,
            AdaptationProfile.Starter.ComboLengthStep,
            PureUserDataJsonReader.Items(p.AppliedFeedbackEntryIds, "profile.appliedFeedbackEntryIds"));
    }

    private static AdaptationProfile FromV2(TrainingProfileDocumentV2 document)
    {
        var p = document.Profile ?? throw PureUserDataJsonReader.Missing("profile");
        return new AdaptationProfile(
            p.PacePercent ?? throw PureUserDataJsonReader.Missing("profile.pacePercent"),
            p.ComboLengthStep ?? throw PureUserDataJsonReader.Missing("profile.comboLengthStep"),
            PureUserDataJsonReader.Items(p.AppliedFeedbackEntryIds, "profile.appliedFeedbackEntryIds"));
    }
}
