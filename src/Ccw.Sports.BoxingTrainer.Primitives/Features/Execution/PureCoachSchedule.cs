using Ccw.Sports.BoxingTrainer.Domain.Audio;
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
/// When the coach makes useful announcements during a round or rest. Times are offsets from the start of the segment; the execution engine speaks them on
/// its training clock. Pure and deterministic.
/// </summary>
public static class PureCoachSchedule
{
    private static readonly TimeSpan Earliest = TimeSpan.FromSeconds(5);

    /// <summary>The announcements during a round of <paramref name="duration"/>, including its finisher when it has one.</summary>
    public static IReadOnlyList<CoachMark> RoundMarks(TimeSpan duration, TimeSpan? finisher)
    {
        var mark = finisher is { } length ? new CoachMark(duration - length, [CoachLine.Finisher, CoachLine.ThirtySecondsStart]) : null;
        return mark is not null && mark.Offset >= Earliest ? [mark] : [];
    }

    /// <summary>The announcements of a rest.</summary>
    public static IReadOnlyList<CoachMark> RestMarks(TimeSpan rest, UpcomingBlock upcoming)
    {
        var marks = new List<CoachMark> { new(TimeSpan.Zero, [CoachLine.Rest]) };
        if (rest >= TimeSpan.FromSeconds(30))
        {
            if (upcoming != UpcomingBlock.Other)
            {
                marks.Add(Before(rest, 20, upcoming == UpcomingBlock.LastRound ? CoachLine.LastRoundComing : CoachLine.NextRound));
            }
        }

        return [.. marks.OrderBy(m => m.Offset)];
    }

    /// <summary>The useful breathing reminder for a warm-up or cool-down movement.</summary>
    public static AudioFragmentKey BreathReminder() => PureAudioVocabulary.ForInstruction(AudioInstructionCue.Breathe);

    private static CoachMark Before(TimeSpan end, int seconds, CoachLine line) => new(end - TimeSpan.FromSeconds(seconds), [line]);
}
