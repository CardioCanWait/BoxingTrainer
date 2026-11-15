using Ccw.Sports.BoxingTrainer.Domain.Adaptation;
using Ccw.Sports.BoxingTrainer.Domain.UserData;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Adaptation;

/// <summary>
/// The deterministic rules that turn one session's <see cref="WorkoutFeedback"/> into small changes of the <see cref="AdaptationProfile"/>. The three dials
/// are adapted independently, each from its own question: intensity from the exertion rating, command pace from the pacing answer, complexity from the
/// difficulty answer. A single session can never overcorrect:
/// <list type="bullet">
/// <item>every dial has a per-session step cap (<see cref="MaxLevelStep"/>, <see cref="MaxPaceStep"/>), reached only by an unambiguous answer;</item>
/// <item>an exertion of 6 to 8 is "about right" and changes nothing; further away the push grows linearly up to the cap at 4 or below / 10;</item>
/// <item>a push that reverses the previous one is halved (<see cref="ReversalDamping"/>), so contradictory sessions settle instead of oscillating;</item>
/// <item>a session that was ended early can only lower a dial, never raise it, because an unfinished workout says nothing about it being too easy;</item>
/// <item>results are clamped to the profile's ranges.</item>
/// </list>
/// Pure and side-effect free: same inputs, same outputs.
/// </summary>
public static class PureAdaptationEngine
{
    /// <summary>Largest change of intensity or complexity from one session.</summary>
    public const double MaxLevelStep = 0.5;

    /// <summary>Largest change of the command pace (percent points) from one session.</summary>
    public const double MaxPaceStep = 5;

    /// <summary>Factor applied to a push that reverses the previous push of the same dial.</summary>
    public const double ReversalDamping = 0.5;

    /// <summary>Exertion considered "about right": ratings from this value to <see cref="TargetExertionMax"/> do not move the intensity.</summary>
    public const int TargetExertionMin = 6;

    /// <summary>Upper end of the "about right" exertion band.</summary>
    public const int TargetExertionMax = 8;

    private const double ExertionCentre = 7;
    private const double ExertionSpan = 3;

    /// <summary>
    /// Applies the feedback of one finished session. If the profile already processed this session's feedback (<see cref="AdaptationProfile.HasApplied"/>
    /// for the <see cref="WorkoutFeedback.HistoryEntryId"/>) it is returned unchanged with zero changes.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="status"/> is not a defined completion status.</exception>
    public static AdaptationOutcome Apply(AdaptationProfile profile, WorkoutFeedback feedback, WorkoutCompletionStatus status)
    {
        ArgumentNullException.ThrowIfNull(profile);
        ArgumentNullException.ThrowIfNull(feedback);

        if (!Enum.IsDefined(status))
        {
            throw new ArgumentOutOfRangeException(nameof(status), status, "Undefined completion status.");
        }

        if (profile.HasApplied(feedback.HistoryEntryId))
        {
            return new AdaptationOutcome(profile, 0, 0, 0);
        }

        var endedEarly = status == WorkoutCompletionStatus.EndedEarly;
        var intensity = Step(profile.Intensity, IntensitySignal(feedback.Exertion), MaxLevelStep, profile.LastIntensityDirection, endedEarly,
            AdaptationProfile.MinLevel, AdaptationProfile.MaxLevel);
        var pace = Step(profile.PacePercent, PaceSignal(feedback.Pacing), MaxPaceStep, profile.LastPaceDirection, endedEarly,
            AdaptationProfile.MinPacePercent, AdaptationProfile.MaxPacePercent);
        var complexity = Step(profile.Complexity, ComplexitySignal(feedback.Difficulty), MaxLevelStep, profile.LastComplexityDirection, endedEarly,
            AdaptationProfile.MinLevel, AdaptationProfile.MaxLevel);

        var updated = new AdaptationProfile(
            intensity.Value,
            pace.Value,
            complexity.Value,
            intensity.Direction,
            pace.Direction,
            complexity.Direction,
            profile.FeedbackCount + 1,
            profile.AppliedFeedbackEntryIds.Add(feedback.HistoryEntryId));

        return new AdaptationOutcome(
            updated,
            Round(updated.Intensity - profile.Intensity),
            Round(updated.PacePercent - profile.PacePercent),
            Round(updated.Complexity - profile.Complexity));
    }

    /// <summary>Signal in [-1, 1] for the intensity: +1 when the session was far too easy (exertion 4 or lower), -1 when it was maximal, 0 inside the target band.</summary>
    internal static double IntensitySignal(int exertion) =>
        exertion is >= TargetExertionMin and <= TargetExertionMax
            ? 0
            : Math.Clamp((ExertionCentre - exertion) / ExertionSpan, -1, 1);

    internal static double PaceSignal(PacingFeedback pacing) => pacing switch
    {
        PacingFeedback.TooSlow => 1,
        PacingFeedback.TooFast => -1,
        _ => 0,
    };

    internal static double ComplexitySignal(DifficultyFeedback difficulty) => difficulty switch
    {
        DifficultyFeedback.TooSimple => 1,
        DifficultyFeedback.TooComplex => -1,
        _ => 0,
    };

    private static (double Value, AdaptationDirection Direction) Step(
        double current,
        double signal,
        double maxStep,
        AdaptationDirection previous,
        bool endedEarly,
        double min,
        double max)
    {
        if (endedEarly && signal > 0)
        {
            signal = 0;
        }

        if (signal == 0)
        {
            return (current, AdaptationDirection.Hold);
        }

        var direction = signal > 0 ? AdaptationDirection.Raise : AdaptationDirection.Lower;
        var step = signal * maxStep;
        if (previous != AdaptationDirection.Hold && previous != direction)
        {
            step *= ReversalDamping;
        }

        var value = Math.Clamp(current + step, min, max);
        return (value, direction);
    }

    private static double Round(double value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);
}
