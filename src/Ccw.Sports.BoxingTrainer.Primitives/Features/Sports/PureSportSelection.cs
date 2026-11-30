using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Customization;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Sports;

/// <summary>
/// What follows from the sports a user trains: whose turn it is when several workouts are offered, how the selection changes, which weapons start switched off
/// and which sport a hand-picked set of weapons counts as. Each sport is judged by its default <see cref="SportRuleset"/>. Deterministic; used by the
/// workout services and by the screens that choose sports.
/// </summary>
public static class PureSportSelection
{
    /// <summary>The sport for the offer at <paramref name="index"/> (zero or more): the chosen sports are taken in turn, again and again.</summary>
    public static CombatSport Turn(IReadOnlyList<CombatSport> sports, int index)
    {
        ArgumentNullException.ThrowIfNull(sports);
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfZero(sports.Count, nameof(sports));
        return sports[index % sports.Count];
    }

    /// <summary>The selection with <paramref name="sport"/> added or removed, in sport order; removing the last sport changes nothing.</summary>
    public static IReadOnlyList<CombatSport> Toggle(IReadOnlyList<CombatSport> selected, CombatSport sport, bool include)
    {
        ArgumentNullException.ThrowIfNull(selected);
        var changed = (include ? selected.Append(sport) : selected.Where(s => s != sport)).Distinct().Order().ToList();
        return changed.Count == 0 ? selected : changed;
    }

    /// <summary>The weapons (kicks, knees, elbows) none of the sports allows, which therefore start switched off.</summary>
    public static IReadOnlyList<RestrictableCategory> RestrictionsFor(IReadOnlyList<CombatSport> sports)
    {
        ArgumentNullException.ThrowIfNull(sports);
        return Enum.GetValues<RestrictableCategory>()
            .Where(restriction => restriction != RestrictableCategory.Defense && !sports.Any(sport => Allows(sport, restriction)))
            .ToList();
    }

    /// <summary>
    /// The sport a workout with these weapons switched off counts as: the first chosen sport, from the narrowest (boxing) to the widest (Muay Thai), that allows
    /// every weapon left on; when none does, the first of all sports that does.
    /// </summary>
    public static CombatSport SportFor(IReadOnlyList<CombatSport> chosen, IReadOnlyCollection<RestrictableCategory> switchedOff)
    {
        ArgumentNullException.ThrowIfNull(chosen);
        ArgumentNullException.ThrowIfNull(switchedOff);
        return chosen.Order().Concat(Enum.GetValues<CombatSport>().Order()).First(sport => Allows(sport, switchedOff));
    }

    /// <summary>Whether the sport allows every weapon that is not switched off.</summary>
    public static bool Allows(CombatSport sport, IReadOnlyCollection<RestrictableCategory> switchedOff)
    {
        ArgumentNullException.ThrowIfNull(switchedOff);
        return Enum.GetValues<RestrictableCategory>().Except(switchedOff).All(weapon => Allows(sport, weapon));
    }

    private static bool Allows(CombatSport sport, RestrictableCategory restriction) =>
        SportRuleset.DefaultFor(sport).AllowedCategories.Contains(PureCustomWorkoutRequest.CategoryOf(restriction));
}
