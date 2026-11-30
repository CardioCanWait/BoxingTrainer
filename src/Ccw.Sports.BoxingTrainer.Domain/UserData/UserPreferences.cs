using System.Collections.Immutable;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;

namespace Ccw.Sports.BoxingTrainer.Domain.UserData;

/// <summary>
/// The user's standing training choices that seed every new workout: the combat sports they train, the sport last picked for templates, training mode, the equipment they own, the
/// techniques they never want to be called (for example because of an injury) and whether a started workout keeps its warm-up and cool-down. Equipment and technique ids are free-form identifiers owned by
/// the technique library; they are stored trimmed, de-duplicated and ordered so equal preferences always compare and serialize identically.
/// Validated on construction: an instance is always valid. Persisted through <c>IUserPreferencesPort</c>.
/// </summary>
public sealed record UserPreferences : IEquatable<UserPreferences>
{
    /// <summary>
    /// Creates preferences; throws <see cref="DomainValidationException"/> when no sport is given, or for undefined enum values or blank ids.
    /// A <paramref name="templateSport"/> that is missing or not among the sports becomes the first of them.
    /// </summary>
    public UserPreferences(
        IEnumerable<CombatSport> sports,
        TrainingMode trainingMode,
        IEnumerable<string>? equipment = null,
        IEnumerable<string>? excludedTechniqueIds = null,
        bool includeWarmUp = true,
        bool includeCoolDown = true,
        CombatSport? templateSport = null)
    {
        Sports = NormalizeSports(sports);
        TemplateSport = templateSport is { } picked && Sports.Contains(Guard.Defined(picked, nameof(templateSport))) ? picked : Sports[0];
        TrainingMode = Guard.Defined(trainingMode, nameof(trainingMode));
        Equipment = NormalizeIds(equipment, nameof(equipment));
        ExcludedTechniqueIds = NormalizeIds(excludedTechniqueIds, nameof(excludedTechniqueIds));
        IncludeWarmUp = includeWarmUp;
        IncludeCoolDown = includeCoolDown;
    }

    /// <summary>What a user who never changed anything gets: boxing on the heavy bag, no extra equipment, nothing excluded.</summary>
    public static UserPreferences Default { get; } = new([CombatSport.Boxing], TrainingMode.HeavyBag);

    /// <summary>The combat sports the user trains: at least one, distinct, in the order of <see cref="CombatSport"/>.</summary>
    public ImmutableArray<CombatSport> Sports { get; }

    /// <summary>The sport templates are planned for: the last one picked, always one of <see cref="Sports"/>.</summary>
    public CombatSport TemplateSport { get; }

    /// <summary>Preferred training environment.</summary>
    public TrainingMode TrainingMode { get; }

    /// <summary>Ids of the equipment the user owns, ordinal-sorted and distinct.</summary>
    public ImmutableArray<string> Equipment { get; }

    /// <summary>Ids of the techniques that must never be prescribed to this user, ordinal-sorted and distinct.</summary>
    public ImmutableArray<string> ExcludedTechniqueIds { get; }

    /// <summary>Whether a started workout keeps its warm-up.</summary>
    public bool IncludeWarmUp { get; }

    /// <summary>Whether a started workout keeps its cool-down.</summary>
    public bool IncludeCoolDown { get; }

    /// <summary>The same preferences with another choice of warm-up and cool-down.</summary>
    public UserPreferences WithOptionalBlocks(bool includeWarmUp, bool includeCoolDown) =>
        new(Sports, TrainingMode, Equipment, ExcludedTechniqueIds, includeWarmUp, includeCoolDown, TemplateSport);

    /// <summary>The same preferences with other sports; the template sport is kept while it is still among them.</summary>
    public UserPreferences WithSports(IEnumerable<CombatSport> sports) =>
        new(sports, TrainingMode, Equipment, ExcludedTechniqueIds, IncludeWarmUp, IncludeCoolDown, TemplateSport);

    /// <summary>The same preferences with another sport picked for templates.</summary>
    public UserPreferences WithTemplateSport(CombatSport templateSport) =>
        new(Sports, TrainingMode, Equipment, ExcludedTechniqueIds, IncludeWarmUp, IncludeCoolDown, templateSport);

    /// <inheritdoc />
    public bool Equals(UserPreferences? other) =>
        other is not null
        && ImmutableLists.SequenceEqual(Sports, other.Sports)
        && TemplateSport == other.TemplateSport
        && TrainingMode == other.TrainingMode
        && IncludeWarmUp == other.IncludeWarmUp
        && IncludeCoolDown == other.IncludeCoolDown
        && ImmutableLists.SequenceEqual(Equipment, other.Equipment)
        && ImmutableLists.SequenceEqual(ExcludedTechniqueIds, other.ExcludedTechniqueIds);

    /// <inheritdoc />
    public override int GetHashCode() =>
        HashCode.Combine(HashCode.Combine(ImmutableLists.Hash(Sports), TemplateSport), TrainingMode, ImmutableLists.Hash(Equipment), ImmutableLists.Hash(ExcludedTechniqueIds), IncludeWarmUp, IncludeCoolDown);

    private static ImmutableArray<CombatSport> NormalizeSports(IEnumerable<CombatSport>? source)
    {
        var sports = (source ?? throw new DomainValidationException("sports must not be null."))
            .Select(sport => Guard.Defined(sport, "sports"))
            .Distinct()
            .OrderBy(sport => sport)
            .ToImmutableArray();
        return sports.IsEmpty ? throw new DomainValidationException("sports must contain at least one item.") : sports;
    }

    private static ImmutableArray<string> NormalizeIds(IEnumerable<string>? source, string name)
    {
        var items = ImmutableLists.Snapshot(source ?? [], name, requireNonEmpty: false);
        return items
            .Select(id => Guard.NotBlank(id, name).Trim())
            .Distinct(StringComparer.Ordinal)
            .OrderBy(id => id, StringComparer.Ordinal)
            .ToImmutableArray();
    }
}
