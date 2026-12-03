using Ccw.Sports.BoxingTrainer.Domain.Audio;
using Ccw.Sports.BoxingTrainer.Domain.Generation;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Execution;

/// <summary>Something to say at a fixed point of a round or rest.</summary>
/// <param name="Offset">Time from the start of the segment.</param>
/// <param name="Lines">The lines, spoken together in order.</param>
public sealed record CoachMark(TimeSpan Offset, IReadOnlyList<CoachLine> Lines);

/// <summary>What follows a rest, which decides the announcement made during it.</summary>
public enum UpcomingBlock
{
    /// <summary>A round that is not the last one.</summary>
    Round = 1,

    /// <summary>The last of several rounds.</summary>
    LastRound = 2,

    /// <summary>Something that is not announced as a round, such as the cool-down.</summary>
    Other = 3,
}

/// <summary>
/// When the coach speaks besides calling combinations: the time calls of a round, the announcements of a rest and the encouragement between calls. Times are
/// offsets from the start of the segment; the execution engine speaks them on its training clock. Pure and deterministic.
/// </summary>
public static class PureCoachSchedule
{
    private const int MinimumGapSeconds = 20;
    private const int MaximumGapSeconds = 28;

    private static readonly TimeSpan Earliest = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan BreatheAt = TimeSpan.FromSeconds(12);
    private static readonly TimeSpan BreatheClearance = TimeSpan.FromSeconds(4);

    /// <summary>The time calls of a round of <paramref name="duration"/>, ending in a finisher of <paramref name="finisher"/> when it has one.</summary>
    public static IReadOnlyList<CoachMark> RoundMarks(TimeSpan duration, TimeSpan? finisher)
    {
        var marks = new List<CoachMark>();
        if (duration >= TimeSpan.FromSeconds(180))
        {
            marks.Add(Before(duration, 120, CoachLine.TwoMinutesLeft));
        }

        if (duration >= TimeSpan.FromSeconds(90))
        {
            marks.Add(Before(duration, 60, CoachLine.OneMinuteLeft));
        }

        marks.Add(finisher is { } length
            ? new CoachMark(duration - length, [CoachLine.Finisher, CoachLine.ThirtySecondsStart])
            : Before(duration, 30, CoachLine.ThirtySecondsLeft));
        marks.Add(Before(duration, 20, CoachLine.TwentySecondsLeft));
        marks.Add(Before(duration, 10, CoachLine.TenSecondsLeft));
        return [.. marks.Where(m => m.Offset >= Earliest).OrderBy(m => m.Offset)];
    }

    /// <summary>The announcements of a rest.</summary>
    public static IReadOnlyList<CoachMark> RestMarks(TimeSpan rest, UpcomingBlock upcoming)
    {
        var marks = new List<CoachMark> { new(TimeSpan.Zero, [CoachLine.Rest]) };
        if (rest >= TimeSpan.FromSeconds(45))
        {
            marks.Add(Before(rest, 30, CoachLine.ThirtySecondsLeft));
        }

        if (rest >= TimeSpan.FromSeconds(30))
        {
            if (upcoming != UpcomingBlock.Other)
            {
                marks.Add(Before(rest, 20, upcoming == UpcomingBlock.LastRound ? CoachLine.LastRoundComing : CoachLine.NextRound));
            }

            marks.Add(Before(rest, 10, CoachLine.TenSecondsLeft));
        }

        if (rest >= TimeSpan.FromSeconds(MinimumGapSeconds) && marks.All(m => (m.Offset - BreatheAt).Duration() >= BreatheClearance))
        {
            marks.Add(new CoachMark(BreatheAt, [CoachLine.Breathe]));
        }

        return [.. marks.OrderBy(m => m.Offset)];
    }

    /// <summary>The next encouragement: how long to wait after the previous one and which existing phrase to say.</summary>
    public static (TimeSpan Gap, AudioFragmentKey Phrase) NextEncouragement(GenerationRandom random)
    {
        ArgumentNullException.ThrowIfNull(random);
        var gap = TimeSpan.FromSeconds(random.NextInt(MinimumGapSeconds, MaximumGapSeconds));
        AudioFragmentKey[] phrases =
        [
            PureAudioVocabulary.ForFeedback(AudioFeedbackCue.Good),
            PureAudioVocabulary.ForFeedback(AudioFeedbackCue.KeepGoing),
            PureAudioVocabulary.ForFeedback(AudioFeedbackCue.StaySharp),
            PureAudioVocabulary.ForInstruction(AudioInstructionCue.KeepGuardUp),
            PureAudioVocabulary.ForInstruction(AudioInstructionCue.MoveAround),
            PureAudioVocabulary.ForInstruction(AudioInstructionCue.Breathe),
            PureAudioVocabulary.ForInstruction(AudioInstructionCue.ResetStance),
        ];
        return (gap, phrases[random.NextInt(phrases.Length)]);
    }

    /// <summary>
    /// What to say halfway through a warm-up or cool-down exercise, which never tells the user to fight: a cool-down only reminds them to breathe, a warm-up
    /// also cheers them on.
    /// </summary>
    public static AudioFragmentKey CalmEncouragement(GenerationRandom random, bool coolDown)
    {
        ArgumentNullException.ThrowIfNull(random);
        var breathe = PureAudioVocabulary.ForInstruction(AudioInstructionCue.Breathe);
        if (coolDown)
        {
            return breathe;
        }

        AudioFragmentKey[] phrases = [PureAudioVocabulary.ForFeedback(AudioFeedbackCue.Good), PureAudioVocabulary.ForFeedback(AudioFeedbackCue.KeepGoing), breathe];
        return phrases[random.NextInt(phrases.Length)];
    }

    private static CoachMark Before(TimeSpan end, int seconds, CoachLine line) => new(end - TimeSpan.FromSeconds(seconds), [line]);
}
