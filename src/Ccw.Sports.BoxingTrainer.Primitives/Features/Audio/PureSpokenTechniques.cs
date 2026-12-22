using Ccw.Sports.BoxingTrainer.Domain.Audio;
using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Techniques;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;

/// <summary>
/// Decides which recorded clip the coach speaks for each technique of one combination. A technique that exists in a lead
/// and a rear form (hook, uppercut, body hook, teep/front kick, low/middle/high kick, knee, elbow, back fist, back kick) is spoken bare
/// ("hook") when its side is the opposite of the previous strike, which is the default the app teaches the user, and with
/// an explicit "left"/"right" clip ("right hook") when it is on the same side as the previous strike or opens the
/// combination. Which side is left follows the user's <see cref="FighterStance"/> and any earlier technique that changes the practitioner's relative stance
/// (<see cref="PureFighterStance"/>). Lead hand and lead leg share one side scale, as do rear hand and rear leg.
/// Defences, footwork and conditioning never change the tracked side; a technique whose <see cref="StanceEffect"/> is
/// <see cref="StanceEffect.Changes"/> flips it, because lead and rear are exchanged afterwards. In
/// <see cref="TechniqueCueStyle.Numbers"/> the six standard punches are spoken as numbers (which stay stance-relative); every
/// other technique follows the name rules. Deterministic, with no playback or timing. Consumed by <see cref="Execution.PureDrillCuePlan"/>.
/// </summary>
public static class PureSpokenTechniques
{
    private const string LeadPrefix = "lead-";
    private const string RearPrefix = "rear-";

    private static readonly (string TechniqueId, string KeyName)[] StandardNumbers =
    [
        ("jab", "number-1"),
        ("cross", "number-2"),
        ("lead-hook", "number-3"),
        ("rear-hook", "number-4"),
        ("lead-uppercut", "number-5"),
        ("rear-uppercut", "number-6"),
    ];

    private static readonly string[] SidedFamilies =
    [
        "hook", "uppercut", "body-hook", "teep", "low-kick", "middle-kick", "high-kick", "knee", "elbow", "back-fist", "back-kick",
    ];

    /// <summary>Resolves the clip to speak for each of <paramref name="calls"/>, in order; the combination starts with no previous strike.</summary>
    /// <param name="calls">The techniques of one combination, in the order they are called.</param>
    /// <param name="style">Names or standard punch numbers.</param>
    /// <param name="stance">The user's stance, which decides the explicit side words.</param>
    /// <param name="catalog">Source of each technique's stance effect; technique ids missing from the catalog are skipped and do not change the tracked side.</param>
    public static IReadOnlyList<AudioFragmentKey> Resolve(
        IReadOnlyList<TechniqueCall> calls, TechniqueCueStyle style, FighterStance stance, TechniqueCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(calls);
        ArgumentNullException.ThrowIfNull(catalog);

        var keys = new List<AudioFragmentKey>(calls.Count);
        Side? tracked = null;
        var orientation = StanceOrientation.Original;
        foreach (var call in calls)
        {
            if (!catalog.TryGet(call.TechniqueId, out var definition))
            {
                continue;
            }

            var side = SideOf(call);
            keys.Add(KeyFor(call, side, tracked, style, stance, orientation));

            if (side is not null)
            {
                tracked = side;
            }

            if (definition.StanceEffect == StanceEffect.Changes)
            {
                orientation = orientation == StanceOrientation.Original ? StanceOrientation.Switched : StanceOrientation.Original;
                if (tracked is not null)
                {
                    tracked = Opposite(tracked.Value);
                }
            }
        }

        return keys;
    }

    /// <summary>The bare (side-less) technique keys a complete voice pack needs, one per sided family.</summary>
    public static IReadOnlyList<AudioFragmentKey> BareKeys() =>
        SidedFamilies.Select(family => new AudioFragmentKey(AudioFragmentCategory.Technique, family)).ToArray();

    /// <summary>The explicit side keys a complete voice pack needs: a left and a right clip per sided family.</summary>
    public static IReadOnlyList<AudioFragmentKey> SidedKeys() =>
        SidedFamilies.SelectMany(family => new[] { Sided(true, family), Sided(false, family) }).ToArray();

    /// <summary>Whether a technique exists in a lead and a rear form, so it has no clip of its own id and is spoken bare or as left or right.</summary>
    public static bool IsSided(string techniqueId)
    {
        ArgumentNullException.ThrowIfNull(techniqueId);
        return FamilyOf(techniqueId) is not null;
    }

    /// <summary>The standard number (1 to 6) of a punch, or null for a technique that is always called by name.</summary>
    public static int? NumberFor(string techniqueId)
    {
        var index = Array.FindIndex(StandardNumbers, n => string.Equals(n.TechniqueId, techniqueId, StringComparison.Ordinal));
        return index < 0 ? null : index + 1;
    }

    /// <summary>The number keys <see cref="TechniqueCueStyle.Numbers"/> needs, for the punches 1 to 6 in order.</summary>
    public static IReadOnlyList<AudioFragmentKey> NumberKeys() =>
        StandardNumbers.Select(n => new AudioFragmentKey(AudioFragmentCategory.Technique, n.KeyName)).ToArray();

    private static AudioFragmentKey KeyFor(
        TechniqueCall call, Side? side, Side? tracked, TechniqueCueStyle style, FighterStance stance, StanceOrientation orientation)
    {
        if (style == TechniqueCueStyle.Numbers)
        {
            foreach (var (techniqueId, keyName) in StandardNumbers)
            {
                if (techniqueId == call.TechniqueId)
                {
                    return new AudioFragmentKey(AudioFragmentCategory.Technique, keyName);
                }
            }
        }

        var family = FamilyOf(call.TechniqueId);
        if (family is null || side is null)
        {
            return PureAudioVocabulary.ForTechnique(call);
        }

        return tracked is not null && side.Value == Opposite(tracked.Value)
            ? new AudioFragmentKey(AudioFragmentCategory.Technique, family)
            : Sided(PureFighterStance.IsLeft(side.Value == Side.Lead, stance, orientation), family);
    }

    private static AudioFragmentKey Sided(bool left, string family) =>
        new(AudioFragmentCategory.Technique, (left ? "left-" : "right-") + family);

    private static string? FamilyOf(string techniqueId)
    {
        var family = techniqueId.StartsWith(LeadPrefix, StringComparison.Ordinal) ? techniqueId[LeadPrefix.Length..]
            : techniqueId.StartsWith(RearPrefix, StringComparison.Ordinal) ? techniqueId[RearPrefix.Length..]
            : null;
        return family is not null && Array.IndexOf(SidedFamilies, family) >= 0 ? family : null;
    }

    private static Side? SideOf(TechniqueCall call) => call.Limb switch
    {
        StanceLimb.LeadHand or StanceLimb.LeadLeg => Side.Lead,
        StanceLimb.RearHand or StanceLimb.RearLeg => Side.Rear,
        _ => call.TechniqueId.StartsWith(LeadPrefix, StringComparison.Ordinal) ? Side.Lead
            : call.TechniqueId.StartsWith(RearPrefix, StringComparison.Ordinal) ? Side.Rear
            : null,
    };

    private static Side Opposite(Side side) => side == Side.Lead ? Side.Rear : Side.Lead;

    private enum Side
    {
        Lead,
        Rear,
    }
}
