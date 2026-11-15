using Ccw.Sports.BoxingTrainer.Domain.Generation;
using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;

namespace Ccw.Sports.BoxingTrainer.Domain.Planning;

/// <summary>The technique family a planned round concentrates on.</summary>
internal enum RoundTheme
{
    /// <summary>Jab, cross and their body variants.</summary>
    StraightPunches = 1,

    /// <summary>All punches, hooks and uppercuts included.</summary>
    Punches = 2,

    /// <summary>Kicks, knees and elbows with straight punches for punch-kick transitions.</summary>
    Kicks = 3,

    /// <summary>Punches and defensive movements, so defence and counters are combined.</summary>
    DefenceAndCounters = 4,

    /// <summary>Every technique the ruleset and skill level allow.</summary>
    Mixed = 5,
}

/// <summary>
/// Turns a <see cref="RoundTheme"/> into generator input: the technique pool of the theme, the anchor techniques that must appear in the round, and the
/// <see cref="EmphasisProfile"/> that restricts <see cref="RoundDrillGenerator"/> to that pool while honouring the user's own emphasis (excluded stays
/// excluded, mandatory stays mandatory). Pure and deterministic.
/// </summary>
internal static class RoundThemes
{
    private static readonly string[] StraightIds = ["jab", "cross", "body-jab", "body-cross"];

    /// <summary>Whether the matrix can host the theme at all (for example no kicks under boxing rules).</summary>
    public static bool IsAvailable(RoundTheme theme, TransitionMatrix matrix) =>
        theme != RoundTheme.Kicks || matrix.Techniques.Any(t => t.Category == TechniqueCategory.Kick);

    /// <summary>The techniques of the theme that the matrix offers.</summary>
    public static IReadOnlyList<TechniqueDefinition> Pool(RoundTheme theme, TransitionMatrix matrix) =>
        [.. matrix.Techniques.Where(t => InPool(theme, t))];

    /// <summary>Picks up to two anchor techniques that define the round, deterministically from <paramref name="random"/>.</summary>
    public static IReadOnlyList<string> Anchors(RoundTheme theme, TransitionMatrix matrix, GenerationRandom random)
    {
        var pool = Pool(theme, matrix);
        switch (theme)
        {
            case RoundTheme.StraightPunches:
                return [.. new[] { "jab", "cross" }.Where(matrix.Contains)];
            case RoundTheme.Punches:
                return PickOne(pool.Where(t => t.Id.Contains("hook", StringComparison.Ordinal) || t.Id.Contains("uppercut", StringComparison.Ordinal)), random);
            case RoundTheme.Kicks:
                return PickOne(pool.Where(t => t.Category == TechniqueCategory.Kick), random);
            case RoundTheme.DefenceAndCounters:
                return PickOne(pool.Where(t => t.Category == TechniqueCategory.Defense), random);
            default:
                return [];
        }
    }

    /// <summary>Builds the emphasis restricting generation to the theme pool plus the anchors, merged with the user's emphasis.</summary>
    public static EmphasisProfile Emphasis(RoundTheme theme, TransitionMatrix matrix, EmphasisProfile user, IEnumerable<string> anchors, bool allowConditioning)
    {
        var anchorSet = anchors.ToHashSet(StringComparer.Ordinal);
        var levels = new List<KeyValuePair<string, TechniqueEmphasis>>();
        foreach (var technique in matrix.Techniques)
        {
            var level = user.Get(technique.Id);
            if (level != TechniqueEmphasis.Excluded)
            {
                var inPool = InPool(theme, technique) && (allowConditioning || technique.Category != TechniqueCategory.Conditioning);
                if (!inPool && level != TechniqueEmphasis.Mandatory)
                {
                    level = TechniqueEmphasis.Excluded;
                }
                else if (level == TechniqueEmphasis.Normal && anchorSet.Contains(technique.Id))
                {
                    level = TechniqueEmphasis.Mandatory;
                }
            }

            levels.Add(new(technique.Id, level));
        }

        return EmphasisProfile.Create(levels);
    }

    private static bool InPool(RoundTheme theme, TechniqueDefinition technique) => theme switch
    {
        RoundTheme.StraightPunches => StraightIds.Contains(technique.Id),
        RoundTheme.Punches => technique.Category == TechniqueCategory.Punch,
        RoundTheme.Kicks => technique.Category is TechniqueCategory.Kick or TechniqueCategory.Knee or TechniqueCategory.Elbow
            || StraightIds.Contains(technique.Id),
        RoundTheme.DefenceAndCounters => technique.Category is TechniqueCategory.Punch or TechniqueCategory.Defense,
        _ => true,
    };

    private static IReadOnlyList<string> PickOne(IEnumerable<TechniqueDefinition> candidates, GenerationRandom random)
    {
        var list = candidates.OrderBy(t => t.Id, StringComparer.Ordinal).ToList();
        return list.Count == 0 ? [] : [list[random.NextInt(list.Count)].Id];
    }
}
