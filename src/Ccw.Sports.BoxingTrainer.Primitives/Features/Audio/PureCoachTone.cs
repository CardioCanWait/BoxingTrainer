using Ccw.Sports.BoxingTrainer.Domain.Audio;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;

/// <summary>
/// The tone table: how each line is delivered in each part of the training. The cool-down is relaxing throughout; the lead-in, warm-up, rests and closing are
/// normal. A round is energetic except for the lines listed in <see cref="NormalInRound"/> and the encouragement, so changing how a line is said means editing
/// that list. Pure and deterministic; the execution engine applies it to every key before it estimates or speaks it.
/// </summary>
public static class PureCoachTone
{
    /// <summary>Lines said in a normal voice even in the middle of a round: they inform or reassure and are no commands.</summary>
    private static readonly HashSet<AudioFragmentKey> NormalInRound =
    [
        PureCoachLines.Key(CoachLine.TwoMinutesLeft),
        PureCoachLines.Key(CoachLine.OneMinuteLeft),
        PureCoachLines.Key(CoachLine.ThirtySecondsLeft),
        PureCoachLines.Key(CoachLine.TwentySecondsLeft),
        PureCoachLines.Key(CoachLine.LastRound),
        PureCoachLines.Key(CoachLine.LastRoundComing),
        PureCoachLines.Key(CoachLine.NextRound),
        PureCoachLines.Key(CoachLine.Rest),
        PureCoachLines.Key(CoachLine.Breathe),
    ];

    /// <summary>The tone of <paramref name="key"/> spoken at <paramref name="moment"/>.</summary>
    public static VoiceTone For(AudioFragmentKey key, CoachMoment moment)
    {
        ArgumentNullException.ThrowIfNull(key);
        return moment switch
        {
            CoachMoment.CoolDown => VoiceTone.Relaxing,
            CoachMoment.Round when key.Category != AudioFragmentCategory.Feedback && !NormalInRound.Contains(key.Line) => VoiceTone.Energetic,
            _ => VoiceTone.Normal,
        };
    }

    /// <summary>The fragments, each in its tone for <paramref name="moment"/>.</summary>
    public static IReadOnlyList<AudioFragmentKey> Apply(IReadOnlyList<AudioFragmentKey> fragments, CoachMoment moment)
    {
        ArgumentNullException.ThrowIfNull(fragments);
        return [.. fragments.Select(f => f.WithTone(For(f, moment)))];
    }
}
