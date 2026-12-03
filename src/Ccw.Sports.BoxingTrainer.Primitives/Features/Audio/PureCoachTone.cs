using Ccw.Sports.BoxingTrainer.Domain.Audio;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;

/// <summary>
/// The tone table: how each line is delivered at each moment. Outside training rounds everything is calm, as are the rest and breathing lines and the pace
/// confirmations everywhere. In a round, technique calls, instructions and the lines that start and stop it are commands; lengths ("Thirty seconds!") are
/// commands when they announce an exercise and motivating when they are a time call; every other line is motivating. Pure and deterministic; the execution
/// engine applies it to every key before it estimates or speaks it.
/// </summary>
public static class PureCoachTone
{
    private static readonly HashSet<AudioFragmentKey> AlwaysCalm =
    [
        .. PureCoachLines.Variants(CoachLine.Rest),
        .. PureCoachLines.Variants(CoachLine.Breathe),
        PureAudioVocabulary.ForFeedback(AudioFeedbackCue.SlowingDown),
        PureAudioVocabulary.ForFeedback(AudioFeedbackCue.SpeedingUp),
    ];

    private static readonly HashSet<AudioFragmentKey> Lengths = [.. PureCoachLines.Variants(CoachLine.ThirtySecondsStart)];

    private static readonly HashSet<AudioFragmentKey> RoundBells =
    [
        PureAudioVocabulary.ForTransition(AudioTransitionCue.RoundStart),
        PureAudioVocabulary.ForTransition(AudioTransitionCue.RoundEnd),
    ];

    /// <summary>The tone of <paramref name="key"/> spoken at <paramref name="moment"/>.</summary>
    public static VoiceTone For(AudioFragmentKey key, CoachMoment moment)
    {
        ArgumentNullException.ThrowIfNull(key);
        var line = key.WithTone(null);
        if (moment == CoachMoment.Easy || AlwaysCalm.Contains(line))
        {
            return VoiceTone.Calm;
        }

        if (line.Category == AudioFragmentCategory.Duration || Lengths.Contains(line))
        {
            return moment == CoachMoment.RoundTimeCall ? VoiceTone.Motivating : VoiceTone.Command;
        }

        return line.Category is AudioFragmentCategory.Technique or AudioFragmentCategory.Instruction || RoundBells.Contains(line)
            ? VoiceTone.Command
            : VoiceTone.Motivating;
    }

    /// <summary>The fragments, each in its tone for <paramref name="moment"/>.</summary>
    public static IReadOnlyList<AudioFragmentKey> Apply(IReadOnlyList<AudioFragmentKey> fragments, CoachMoment moment)
    {
        ArgumentNullException.ThrowIfNull(fragments);
        return [.. fragments.Select(f => f.WithTone(For(f, moment)))];
    }
}
