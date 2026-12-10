using Ccw.Sports.BoxingTrainer.Domain.Workouts;

namespace Ccw.Sports.BoxingTrainer.Domain.Techniques;

/// <summary>
/// The pure biomechanical transition grammar: decides whether technique B may directly follow technique A using only
/// their <see cref="TechniqueDefinition"/> metadata (category, stance-relative limb, cadence, range, repeatability).
/// Rules are evaluated in the fixed order of <see cref="TransitionRule"/>, and the first violated rule is reported, so
/// results are deterministic. The supplied progressions allow two narrow range transitions: a lead uppercut into either high kick, and a rear round kick into a lead knee. Sport legality and skill gating are not decided here; see <see cref="SportRuleset"/> and
/// <see cref="TransitionMatrix"/>. Defences and footwork connect freely with strikes, which is what allows counters.
/// </summary>
public static class TransitionRules
{
    /// <summary>Evaluates whether <paramref name="next"/> may directly follow <paramref name="previous"/>.</summary>
    public static TransitionVerdict Evaluate(TechniqueDefinition previous, TechniqueDefinition next)
    {
        ArgumentNullException.ThrowIfNull(previous);
        ArgumentNullException.ThrowIfNull(next);

        if (previous.Category != next.Category && (IsIsolated(previous) || IsIsolated(next)))
        {
            return TransitionVerdict.Invalid(TransitionRule.ConditioningIsolation);
        }

        if (previous.Id == next.Id && !next.Repeatable)
        {
            return TransitionVerdict.Invalid(TransitionRule.NotRepeatable);
        }

        if (previous.Limb == StanceLimb.RearLeg && previous.Cadence == TechniqueCadence.Committed && next.Limb == StanceLimb.LeadLeg
            && !IsRearKickToLeadKnee(previous, next))
        {
            return TransitionVerdict.Invalid(TransitionRule.RearToLeadLeg);
        }

        if (previous.IsStrike && next.IsStrike
            && (previous.Category != TechniqueCategory.Punch || next.Category != TechniqueCategory.Punch)
            && Math.Abs(previous.Range - next.Range) >= 2
            && !IsUppercutToHighKick(previous, next)
            && !IsRearKickToLeadKnee(previous, next))
        {
            return TransitionVerdict.Invalid(TransitionRule.RangeSkip);
        }

        return TransitionVerdict.Valid;
    }

    private static bool IsUppercutToHighKick(TechniqueDefinition previous, TechniqueDefinition next) =>
        previous.Id == "lead-uppercut"
        && next.Id is "lead-high-kick" or "rear-high-kick";

    private static bool IsRearKickToLeadKnee(TechniqueDefinition previous, TechniqueDefinition next) =>
        previous.Id is "rear-low-kick" or "rear-middle-kick"
        && next.Id == "lead-knee";

    /// <summary>Exercises and warm-up movements each follow only their own kind.</summary>
    private static bool IsIsolated(TechniqueDefinition technique) => technique.Category is TechniqueCategory.Conditioning or TechniqueCategory.WarmUp or TechniqueCategory.CoolDown;

    /// <summary>
    /// Whether <paramref name="counter"/> is a valid counter: <paramref name="defense"/> must answer the
    /// <paramref name="incoming"/> strike, <paramref name="counter"/> must be a strike, and the defence-to-counter
    /// transition must itself be valid.
    /// </summary>
    public static bool IsValidCounter(TechniqueDefinition incoming, TechniqueDefinition defense, TechniqueDefinition counter)
    {
        ArgumentNullException.ThrowIfNull(incoming);
        ArgumentNullException.ThrowIfNull(defense);
        ArgumentNullException.ThrowIfNull(counter);
        return defense.Answers(incoming) && counter.IsStrike && Evaluate(defense, counter).IsValid;
    }
}
