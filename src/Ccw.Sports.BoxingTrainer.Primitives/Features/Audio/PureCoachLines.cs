using Ccw.Sports.BoxingTrainer.Domain.Audio;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;

/// <summary>
/// The recorded wordings of every <see cref="CoachLine"/>. The first wording of a line is the recording the app already had where there is one; the others are
/// transition fragments named after the line. <see cref="Rotation"/> orders the wordings for a given use so consecutive uses start with different ones and the
/// rest serve as fallbacks when a voice pack lacks a recording. Pure and deterministic; the execution engine keeps the use counter.
/// </summary>
public static class PureCoachLines
{
    private static readonly (CoachLine Line, AudioFragmentKey? Existing, string Name)[] Catalog =
    [
        (CoachLine.TwoMinutesLeft, null, "two-minutes-left"),
        (CoachLine.OneMinuteLeft, null, "one-minute-left"),
        (CoachLine.ThirtySecondsLeft, Duration("30-seconds"), "thirty-seconds-left"),
        (CoachLine.ThirtySecondsStart, Duration("30-seconds"), "thirty-seconds-start"),
        (CoachLine.TwentySecondsLeft, Duration("20-seconds"), "twenty-seconds-left"),
        (CoachLine.TenSecondsLeft, Transition("ten-seconds-left"), "ten-seconds-left"),
        (CoachLine.Finisher, null, "finisher"),
        (CoachLine.Rest, Transition("rest-start"), "rest-start"),
        (CoachLine.NextRound, null, "next-round"),
        (CoachLine.LastRoundComing, null, "last-round-coming"),
        (CoachLine.LastRound, Transition("last-round"), "last-round"),
        (CoachLine.WarmUpShadow, null, "warm-up-shadow"),
    ];

    private const int Wordings = 3;

    /// <summary>All wordings of a line, the first one first.</summary>
    public static IReadOnlyList<AudioFragmentKey> Variants(CoachLine line)
    {
        if (line == CoachLine.Breathe)
        {
            return [PureAudioVocabulary.ForInstruction(AudioInstructionCue.Breathe)];
        }

        var entry = Catalog.FirstOrDefault(e => e.Line == line);
        if (entry.Name is null)
        {
            throw new InvalidOperationException($"Coach line '{line}' has no wording.");
        }

        var first = entry.Existing ?? Transition(entry.Name);
        return [first, .. Enumerable.Range(2, Wordings - 1).Select(n => Transition($"{entry.Name}-{n}"))];
    }

    /// <summary>The wordings of a line in the order to try them for its use number <paramref name="turn"/> (counted from zero).</summary>
    public static IReadOnlyList<AudioFragmentKey> Rotation(CoachLine line, int turn)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(turn);
        var variants = Variants(line);
        return [.. Enumerable.Range(0, variants.Count).Select(i => variants[(turn + i) % variants.Count])];
    }

    /// <summary>The keys a voice pack needs for the coach lines beyond the instruction, transition, feedback and duration cues.</summary>
    public static IReadOnlyList<AudioFragmentKey> NewKeys() =>
        [.. Catalog.SelectMany(e => Variants(e.Line).Skip(e.Existing is null ? 0 : 1))];

    private static AudioFragmentKey Transition(string name) => new(AudioFragmentCategory.Transition, name);

    private static AudioFragmentKey Duration(string name) => new(AudioFragmentCategory.Duration, name);
}
