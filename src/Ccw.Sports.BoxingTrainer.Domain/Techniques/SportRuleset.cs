using System.Collections.Immutable;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;

namespace Ccw.Sports.BoxingTrainer.Domain.Techniques;

/// <summary>
/// Technique legality for one ruleset of a <see cref="CombatSport"/>. The id is the value stored in
/// <see cref="WorkoutPlan.RulesetId"/> and is unique within the sport (e.g. kickboxing "k-1"); kickboxing rulesets
/// deliberately differ so nothing assumes all variants share the same permitted techniques. A technique is legal when
/// the sport's vocabulary contains it (<see cref="TechniqueDefinition.Sports"/>), its category is allowed by the ruleset
/// and, for kicks, low kicks are not prohibited. Defences must answer at least one legal strike category and target
/// combination; footwork and conditioning are legal wherever their sport vocabulary lists them. Immutable; the built-in
/// rulesets are exposed as static members and <see cref="All"/>.
/// </summary>
public sealed class SportRuleset
{
    private static readonly TechniqueCategory[] Common =
    [
        TechniqueCategory.Punch, TechniqueCategory.Defense, TechniqueCategory.Footwork, TechniqueCategory.Conditioning, TechniqueCategory.WarmUp,
        TechniqueCategory.CoolDown,
    ];

    /// <summary>Boxing: punches, defences, simple footwork and conditioning.</summary>
    public static readonly SportRuleset Boxing = new(CombatSport.Boxing, "standard", Common, allowsLowKicks: false);

    /// <summary>K-1 style kickboxing: punches, kicks including low kicks, knees; no elbows.</summary>
    public static readonly SportRuleset KickboxingK1 = new(CombatSport.Kickboxing, "k-1",
        [.. Common, TechniqueCategory.Kick, TechniqueCategory.Knee], allowsLowKicks: true);

    /// <summary>Full-contact kickboxing: punches and kicks above the belt only; no low kicks, knees or elbows.</summary>
    public static readonly SportRuleset KickboxingFullContact = new(CombatSport.Kickboxing, "full-contact",
        [.. Common, TechniqueCategory.Kick], allowsLowKicks: false);

    /// <summary>Muay Thai: punches, kicks of every level, teeps, knees and elbows.</summary>
    public static readonly SportRuleset MuayThai = new(CombatSport.MuayThai, "standard",
        [.. Common, TechniqueCategory.Kick, TechniqueCategory.Knee, TechniqueCategory.Elbow], allowsLowKicks: true);

    /// <summary>All built-in rulesets, ordered by sport.</summary>
    public static readonly ImmutableArray<SportRuleset> All = [Boxing, KickboxingK1, KickboxingFullContact, MuayThai];

    /// <summary>Creates a ruleset.</summary>
    /// <param name="sport">Sport the ruleset belongs to.</param>
    /// <param name="id">Ruleset key, unique within the sport.</param>
    /// <param name="allowedCategories">Technique categories permitted by the ruleset (non-empty).</param>
    /// <param name="allowsLowKicks">Whether kicks at <see cref="TargetLevel.Low"/> are permitted.</param>
    public SportRuleset(CombatSport sport, string id, IEnumerable<TechniqueCategory> allowedCategories, bool allowsLowKicks)
    {
        Sport = Guard.Defined(sport, nameof(sport));
        Id = Guard.NotBlank(id, nameof(id));
        if (allowedCategories is null)
        {
            throw new DomainValidationException("allowedCategories must not be null.");
        }

        AllowedCategories = allowedCategories.Distinct().OrderBy(c => c).ToImmutableArray();
        if (AllowedCategories.IsEmpty)
        {
            throw new DomainValidationException("allowedCategories must contain at least one category.");
        }

        foreach (var category in AllowedCategories)
        {
            Guard.Defined(category, nameof(allowedCategories));
        }

        AllowsLowKicks = allowsLowKicks;
    }

    /// <summary>Sport the ruleset belongs to.</summary>
    public CombatSport Sport { get; }

    /// <summary>Ruleset key, unique within <see cref="Sport"/>.</summary>
    public string Id { get; }

    /// <summary>Permitted technique categories, ordered.</summary>
    public ImmutableArray<TechniqueCategory> AllowedCategories { get; }

    /// <summary>Whether low kicks are permitted.</summary>
    public bool AllowsLowKicks { get; }

    /// <summary>Returns the built-in ruleset for the sport and id, or null when none exists.</summary>
    public static SportRuleset? Find(CombatSport sport, string? id) =>
        All.FirstOrDefault(r => r.Sport == sport && string.Equals(r.Id, id, StringComparison.Ordinal));

    /// <summary>The default built-in ruleset of a sport (the first one declared).</summary>
    public static SportRuleset DefaultFor(CombatSport sport) =>
        All.FirstOrDefault(r => r.Sport == sport) ?? throw new DomainValidationException($"No ruleset exists for sport '{sport}'.");

    /// <summary>Whether the technique may be announced under this ruleset.</summary>
    public bool IsLegal(TechniqueDefinition technique)
    {
        ArgumentNullException.ThrowIfNull(technique);
        if (!technique.Sports.Contains(Sport) || !AllowedCategories.Contains(technique.Category))
        {
            return false;
        }

        if (technique.Category == TechniqueCategory.Defense)
        {
            return technique.DefendsAgainst.Any(category => AllowedCategories.Contains(category)
                && technique.DefendsLevels.Any(level => AllowsLowKicks || category != TechniqueCategory.Kick || level != TargetLevel.Low));
        }

        return AllowsLowKicks || technique.Category != TechniqueCategory.Kick || technique.TargetLevel != TargetLevel.Low;
    }

    /// <summary>Returns the techniques of <paramref name="catalog"/> that are legal under this ruleset, in catalogue order.</summary>
    public IEnumerable<TechniqueDefinition> LegalTechniques(TechniqueCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        return catalog.All.Where(IsLegal);
    }

    /// <inheritdoc />
    public override string ToString() => $"{Sport}/{Id}";
}
