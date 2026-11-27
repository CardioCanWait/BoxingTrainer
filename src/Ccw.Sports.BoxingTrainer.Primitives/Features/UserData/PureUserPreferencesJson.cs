using System.Text.Json;
using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Workouts;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.UserData;

/// <summary>
/// Versioned JSON contract for <see cref="UserPreferences"/>. The document carries <c>schemaVersion</c>; the reader reads it first and dispatches
/// to the matching reader, so a future version adds a reader (and a migration to the current model) without disturbing stored v1 files.
/// Missing or unsupported versions fail explicitly with <see cref="UserDataStoreException"/> instead of being guessed at.
/// </summary>
public static class PureUserPreferencesJson
{
    /// <summary>The schema version written by <see cref="Serialize"/>.</summary>
    public const int CurrentSchemaVersion = 1;

    /// <summary>Serializes <paramref name="preferences"/> as a schema-version-1 JSON document.</summary>
    public static string Serialize(UserPreferences preferences)
    {
        ArgumentNullException.ThrowIfNull(preferences);
        var document = new UserPreferencesDocumentV1
        {
            SchemaVersion = CurrentSchemaVersion,
            Preferences = new UserPreferencesDtoV1
            {
                Sport = PureWorkoutPlanWireNames.ToWire(preferences.Sports[0]),
                Sports = [.. preferences.Sports.Select(PureWorkoutPlanWireNames.ToWire)],
                TemplateSport = PureWorkoutPlanWireNames.ToWire(preferences.TemplateSport),
                TrainingMode = PureWorkoutPlanWireNames.ToWire(preferences.TrainingMode),
                Equipment = [.. preferences.Equipment],
                ExcludedTechniqueIds = [.. preferences.ExcludedTechniqueIds],
                IncludeWarmUp = preferences.IncludeWarmUp,
                IncludeCoolDown = preferences.IncludeCoolDown,
            },
        };

        return JsonSerializer.Serialize(document, UserDataJsonContext.Default.UserPreferencesDocumentV1);
    }

    /// <summary>Reads preferences from JSON of any supported schema version.</summary>
    /// <exception cref="UserDataStoreException">The text is malformed, has no or an unsupported schema version, or violates the domain invariants.</exception>
    public static UserPreferences Deserialize(string json) =>
        PureUserDataJsonReader.Read(json, version => version switch
        {
            1 => FromV1(JsonSerializer.Deserialize(json, UserDataJsonContext.Default.UserPreferencesDocumentV1)
                ?? throw new UserDataStoreException(UserDataStoreError.Malformed, "The document is empty.")),
            _ => throw PureUserDataJsonReader.UnsupportedVersion(version, CurrentSchemaVersion),
        });

    private static UserPreferences FromV1(UserPreferencesDocumentV1 document)
    {
        var p = document.Preferences ?? throw PureUserDataJsonReader.Missing("preferences");
        return new UserPreferences(
            p.Sports is null
                ? [PureWorkoutPlanWireNames.ParseSport(p.Sport)]
                : [.. PureUserDataJsonReader.Items(p.Sports, "preferences.sports").Select(PureWorkoutPlanWireNames.ParseSport)],
            PureWorkoutPlanWireNames.ParseTrainingMode(p.TrainingMode),
            PureUserDataJsonReader.Items(p.Equipment, "preferences.equipment"),
            PureUserDataJsonReader.Items(p.ExcludedTechniqueIds, "preferences.excludedTechniqueIds"),
            p.IncludeWarmUp ?? true,
            p.IncludeCoolDown ?? true,
            p.TemplateSport is null ? null : PureWorkoutPlanWireNames.ParseSport(p.TemplateSport));
    }
}
