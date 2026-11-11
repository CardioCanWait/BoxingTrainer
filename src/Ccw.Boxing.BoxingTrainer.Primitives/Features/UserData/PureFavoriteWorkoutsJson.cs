using System.Text.Json;
using Ccw.Boxing.BoxingTrainer.Domain.UserData;
using Ccw.Boxing.BoxingTrainer.Primitives.Features.Workouts;

namespace Ccw.Boxing.BoxingTrainer.Primitives.Features.UserData;

/// <summary>
/// Versioned JSON contract for the favourite workouts. Each favourite embeds the complete workout-plan document produced by
/// <see cref="PureWorkoutPlanJson"/> (with its own schema version), so the exact plan is restored and the plan format can evolve independently of
/// the favourites envelope. Same versioning rules as <see cref="PureUserPreferencesJson"/>; list order is preserved exactly as given.
/// </summary>
public static class PureFavoriteWorkoutsJson
{
    /// <summary>The schema version written by <see cref="Serialize"/>.</summary>
    public const int CurrentSchemaVersion = 1;

    /// <summary>Serializes <paramref name="favorites"/> as a schema-version-1 JSON document.</summary>
    public static string Serialize(IReadOnlyList<FavoriteWorkout> favorites)
    {
        ArgumentNullException.ThrowIfNull(favorites);
        var document = new FavoriteWorkoutsDocumentV1
        {
            SchemaVersion = CurrentSchemaVersion,
            Favorites = [.. favorites.Select(ToDto)],
        };

        return JsonSerializer.Serialize(document, UserDataJsonContext.Default.FavoriteWorkoutsDocumentV1);
    }

    /// <summary>Reads the favourites from JSON of any supported schema version.</summary>
    /// <exception cref="UserDataStoreException">The text is malformed, has no or an unsupported schema version, or violates the domain invariants (including those of an embedded plan).</exception>
    public static IReadOnlyList<FavoriteWorkout> Deserialize(string json) =>
        PureUserDataJsonReader.Read(json, version => version switch
        {
            1 => FromV1(JsonSerializer.Deserialize(json, UserDataJsonContext.Default.FavoriteWorkoutsDocumentV1)
                ?? throw new UserDataStoreException(UserDataStoreError.Malformed, "The document is empty.")),
            _ => throw PureUserDataJsonReader.UnsupportedVersion(version, CurrentSchemaVersion),
        });

    private static FavoriteWorkoutDtoV1 ToDto(FavoriteWorkout favorite)
    {
        using var plan = JsonDocument.Parse(PureWorkoutPlanJson.Serialize(favorite.Plan));
        return new FavoriteWorkoutDtoV1
        {
            Id = favorite.Id,
            SavedAtMs = favorite.SavedAt.ToUnixTimeMilliseconds(),
            Name = favorite.Name,
            Plan = plan.RootElement.Clone(),
        };
    }

    private static List<FavoriteWorkout> FromV1(FavoriteWorkoutsDocumentV1 document) =>
        PureUserDataJsonReader.Items(document.Favorites, "favorites").Select(FromDto).ToList();

    private static FavoriteWorkout FromDto(FavoriteWorkoutDtoV1 f) => new(
        id: f.Id ?? throw PureUserDataJsonReader.Missing("favorite.id"),
        savedAt: PureUserDataJsonReader.ToTimestamp(f.SavedAtMs, "favorite.savedAtMs"),
        plan: PureWorkoutPlanJson.Deserialize((f.Plan ?? throw PureUserDataJsonReader.Missing("favorite.plan")).GetRawText()),
        name: f.Name);
}
