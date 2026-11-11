using Ccw.Boxing.BoxingTrainer.Domain.Workouts;

namespace Ccw.Boxing.BoxingTrainer.Primitives.Features.CuratedCatalog;

/// <summary>
/// What this build of the app can announce per combat sport, expressed as the technique categories each sport permits.
/// It is the local capability floor a downloaded curated workout must fit (a boxing workout calling a kick is rejected).
/// Kickboxing is the union over its rulesets, because rulesets differ; narrowing to ruleset and technique ids belongs to the
/// technique catalogue, which can tighten <see cref="Supports"/> without changing callers.
/// </summary>
public static class PureCuratedWorkoutCapabilities
{
    /// <summary>True when workouts of <paramref name="sport"/> may call techniques of <paramref name="category"/>.</summary>
    public static bool Supports(CombatSport sport, TechniqueCategory category) => sport switch
    {
        CombatSport.Boxing => category is TechniqueCategory.Punch or TechniqueCategory.Defense
            or TechniqueCategory.Footwork or TechniqueCategory.Conditioning,
        CombatSport.Kickboxing => category is not TechniqueCategory.Elbow,
        CombatSport.MuayThai => Enum.IsDefined(category),
        _ => false,
    };
}
