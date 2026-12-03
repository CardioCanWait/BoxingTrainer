using Ccw.Sports.BoxingTrainer.Domain.Audio;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;

/// <summary>
/// The recording key of every <see cref="CoachLine"/>. A line is one key whatever words it is said with: its wordings are takes of that key in the voice pack,
/// and <c>AudioInstructionService</c> picks one each time. Pure and deterministic.
/// </summary>
public static class PureCoachLines
{
    private static readonly (CoachLine Line, string Name)[] Catalog =
    [
        (CoachLine.TwoMinutesLeft, "two-minutes-left"),
        (CoachLine.OneMinuteLeft, "one-minute-left"),
        (CoachLine.ThirtySecondsLeft, "thirty-seconds-left"),
        (CoachLine.ThirtySecondsStart, "thirty-seconds-start"),
        (CoachLine.TwentySecondsLeft, "twenty-seconds-left"),
        (CoachLine.TenSecondsLeft, "ten-seconds-left"),
        (CoachLine.Finisher, "finisher"),
        (CoachLine.Rest, "rest-start"),
        (CoachLine.NextRound, "next-round"),
        (CoachLine.LastRoundComing, "last-round-coming"),
        (CoachLine.LastRound, "last-round"),
    ];

    /// <summary>The key of a line.</summary>
    public static AudioFragmentKey Key(CoachLine line)
    {
        if (line == CoachLine.Breathe)
        {
            return PureAudioVocabulary.ForInstruction(AudioInstructionCue.Breathe);
        }

        var name = Catalog.FirstOrDefault(e => e.Line == line).Name
            ?? throw new InvalidOperationException($"Coach line '{line}' has no wording.");
        return Transition(name);
    }

    /// <summary>The keys a voice pack needs for the coach lines beyond the instruction, transition, feedback and duration cues.</summary>
    public static IReadOnlyList<AudioFragmentKey> NewKeys()
    {
        var cues = Enum.GetValues<AudioTransitionCue>().Select(PureAudioVocabulary.ForTransition).ToHashSet();
        return [.. Catalog.Select(e => Transition(e.Name)).Where(k => !cues.Contains(k))];
    }

    private static AudioFragmentKey Transition(string name) => new(AudioFragmentCategory.Transition, name);
}
