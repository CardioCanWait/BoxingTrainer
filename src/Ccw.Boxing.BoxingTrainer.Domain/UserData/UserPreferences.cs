using System.Collections.Immutable;
using Ccw.Boxing.BoxingTrainer.Domain.Workouts;

namespace Ccw.Boxing.BoxingTrainer.Domain.UserData;

/// <summary>
/// The user's standing training choices that seed every new workout: preferred combat sport, training mode, the equipment they own and the
/// techniques they never want to be called (for example because of an injury). Equipment and technique ids are free-form identifiers owned by
/// the technique library; they are stored trimmed, de-duplicated and ordered so equal preferences always compare and serialize identically.
/// Validated on construction: an instance is always valid. Persisted through <c>IUserPreferencesPort</c>.
/// </summary>
public sealed record UserPreferences : IEquatable<UserPreferences>
{
    /// <summary>Creates preferences; throws <see cref="DomainValidationException"/> for undefined enum values or blank ids.</summary>
    public UserPreferences(
        CombatSport sport,
        TrainingMode trainingMode,
        IEnumerable<string>? equipment = null,
        IEnumerable<string>? excludedTechniqueIds = null)
    {
        Sport = Guard.Defined(sport, nameof(sport));
        TrainingMode = Guard.Defined(trainingMode, nameof(trainingMode));
        Equipment = NormalizeIds(equipment, nameof(equipment));
        ExcludedTechniqueIds = NormalizeIds(excludedTechniqueIds, nameof(excludedTechniqueIds));
    }

    /// <summary>What a user who never changed anything gets: boxing on the heavy bag, no extra equipment, nothing excluded.</summary>
    public static UserPreferences Default { get; } = new(CombatSport.Boxing, TrainingMode.HeavyBag);

    /// <summary>Preferred combat sport.</summary>
    public CombatSport Sport { get; }

    /// <summary>Preferred training environment.</summary>
    public TrainingMode TrainingMode { get; }

    /// <summary>Ids of the equipment the user owns, ordinal-sorted and distinct.</summary>
    public ImmutableArray<string> Equipment { get; }

    /// <summary>Ids of the techniques that must never be prescribed to this user, ordinal-sorted and distinct.</summary>
    public ImmutableArray<string> ExcludedTechniqueIds { get; }

    /// <inheritdoc />
    public bool Equals(UserPreferences? other) =>
        other is not null
        && Sport == other.Sport
        && TrainingMode == other.TrainingMode
        && ImmutableLists.SequenceEqual(Equipment, other.Equipment)
        && ImmutableLists.SequenceEqual(ExcludedTechniqueIds, other.ExcludedTechniqueIds);

    /// <inheritdoc />
    public override int GetHashCode() =>
        HashCode.Combine(Sport, TrainingMode, ImmutableLists.Hash(Equipment), ImmutableLists.Hash(ExcludedTechniqueIds));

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
