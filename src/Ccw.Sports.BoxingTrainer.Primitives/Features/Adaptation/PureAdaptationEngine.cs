using Ccw.Sports.BoxingTrainer.Domain.Adaptation;
using Ccw.Sports.BoxingTrainer.Domain.Generation;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Adaptation;

/// <summary>
/// The deterministic rules that turn one session's <see cref="WorkoutFeedback"/> into the settings of the next workouts (<see cref="AdaptationProfile"/>).
/// The pace starts from the pace the session finished with (so a pace the athlete chose during the workout is kept) and moves <see cref="PaceStepPercent"/>
/// slower after "too fast" or faster after "too slow", never below <see cref="AdaptationProfile.MinPacePercent"/>. The combination length step moves one
/// punch after "too simple" or "too complex", staying within one punch of normal. "Just right" keeps a setting. Pure and side-effect free.
/// </summary>
public static class PureAdaptationEngine
{
    /// <summary>How far one answer moves the starting pace, in hundredths of the normal pace.</summary>
    public const int PaceStepPercent = 10;

    /// <summary>
    /// Applies the feedback of one session that finished at <paramref name="finishedPacePercent"/> (null when unknown: the stored pace is the starting
    /// point). If the profile already processed this session's feedback it is returned unchanged with zero changes.
    /// </summary>
    public static AdaptationOutcome Apply(AdaptationProfile profile, WorkoutFeedback feedback, int? finishedPacePercent)
    {
        ArgumentNullException.ThrowIfNull(profile);
        ArgumentNullException.ThrowIfNull(feedback);

        if (profile.HasApplied(feedback.HistoryEntryId))
        {
            return new AdaptationOutcome(profile, 0, 0);
        }

        var startingPace = finishedPacePercent ?? profile.PacePercent;
        var pace = NextPace(startingPace, feedback.Pacing);
        var combo = NextComboLengthStep(profile.ComboLengthStep, feedback.Difficulty);
        var updated = new AdaptationProfile(pace, combo, profile.AppliedFeedbackEntryIds.Add(feedback.HistoryEntryId));
        return new AdaptationOutcome(updated, pace - startingPace, combo - profile.ComboLengthStep);
    }

    /// <summary>The starting pace after the pace answer.</summary>
    public static int NextPace(int pacePercent, PacingFeedback pacing)
    {
        var change = pacing switch
        {
            PacingFeedback.TooSlow => PaceStepPercent,
            PacingFeedback.TooFast => -PaceStepPercent,
            _ => 0,
        };
        return (int)Math.Clamp((long)pacePercent + change, AdaptationProfile.MinPacePercent, int.MaxValue);
    }

    /// <summary>The combination length step after the combination answer.</summary>
    public static int NextComboLengthStep(int comboLengthStep, DifficultyFeedback difficulty)
    {
        var change = difficulty switch
        {
            DifficultyFeedback.TooSimple => 1,
            DifficultyFeedback.TooComplex => -1,
            _ => 0,
        };
        return Math.Clamp(comboLengthStep + change, GenerationOptions.MinComboLengthStep, GenerationOptions.MaxComboLengthStep);
    }
}
