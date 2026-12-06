using Ccw.Sports.BoxingTrainer.Domain.Audio;
using Ccw.Sports.BoxingTrainer.Domain.Generation;
using Ccw.Sports.BoxingTrainer.Domain.Planning;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;

/// <summary>
/// The semantic audio vocabulary: deterministic mapping from workout concepts (technique calls, durations, transitions,
/// instructions, feedback) to <see cref="AudioFragmentKey"/>s, plus enumeration of every key a complete voice pack must
/// contain. Keys are fixed here rather than derived from enum member names so renaming a C# member never silently
/// orphans recordings. Durations are whole phrases ("Thirty seconds!") from a closed set because speech cannot be
/// reliably assembled from digit fragments in every language. No file paths or formats appear anywhere in this module.
/// </summary>
public static class PureAudioVocabulary
{
    private static readonly AudioFragmentKey MiddleRoundGo = new(AudioFragmentCategory.Transition, "round-middle-go");
    private static readonly AudioFragmentKey MiddleRoundNext = new(AudioFragmentCategory.Transition, "round-middle-next");

    private static readonly (TimeSpan Duration, string Name)[] AnnouncedDurations =
    [
        (TimeSpan.FromSeconds(5), "5-seconds"),
        (TimeSpan.FromSeconds(10), "10-seconds"),
        (TimeSpan.FromSeconds(15), "15-seconds"),
        (TimeSpan.FromSeconds(20), "20-seconds"),
        (TimeSpan.FromSeconds(30), "30-seconds"),
        (TimeSpan.FromSeconds(45), "45-seconds"),
        (TimeSpan.FromSeconds(60), "1-minute"),
        (TimeSpan.FromSeconds(90), "90-seconds"),
        (TimeSpan.FromMinutes(2), "2-minutes"),
        (TimeSpan.FromMinutes(3), "3-minutes"),
        (TimeSpan.FromMinutes(5), "5-minutes"),
    ];

    /// <summary>Key of the spoken name of a technique: <c>technique.&lt;techniqueId&gt;</c>. Limb and target level are not part of the key.</summary>
    /// <exception cref="DomainValidationException">The technique id is not lowercase kebab-case.</exception>
    public static AudioFragmentKey ForTechnique(TechniqueCall call)
    {
        ArgumentNullException.ThrowIfNull(call);
        return new AudioFragmentKey(AudioFragmentCategory.Technique, call.TechniqueId);
    }

    /// <summary>Key of the whole-phrase announcement for <paramref name="duration"/>; false when the duration has no recorded phrase.</summary>
    public static bool TryForDuration(TimeSpan duration, out AudioFragmentKey key)
    {
        foreach (var (candidate, name) in AnnouncedDurations)
        {
            if (candidate == duration)
            {
                key = new AudioFragmentKey(AudioFragmentCategory.Duration, name);
                return true;
            }
        }

        key = null!;
        return false;
    }

    /// <summary>All durations that have a recorded announcement, ascending.</summary>
    public static IReadOnlyList<TimeSpan> AnnouncedDurationValues() => AnnouncedDurations.Select(d => d.Duration).ToArray();

    /// <summary>Key of an instruction phrase.</summary>
    public static AudioFragmentKey ForInstruction(AudioInstructionCue cue) => new(AudioFragmentCategory.Instruction, cue switch
    {
        AudioInstructionCue.KeepGuardUp => "keep-guard-up",
        AudioInstructionCue.ResetStance => "reset-stance",
        AudioInstructionCue.SwitchStance => "switch-stance",
        AudioInstructionCue.Combine => "combine",
        AudioInstructionCue.Breathe => "breathe",
        AudioInstructionCue.MoveAround => "move-around",
        _ => throw Unmapped(cue),
    });

    /// <summary>Key of a transition phrase.</summary>
    public static AudioFragmentKey ForTransition(AudioTransitionCue cue) => new(AudioFragmentCategory.Transition, cue switch
    {
        AudioTransitionCue.GetReady => "get-ready",
        AudioTransitionCue.RoundStart => "round-start",
        AudioTransitionCue.RoundEnd => "round-end",
        AudioTransitionCue.RestStart => "rest-start",
        AudioTransitionCue.TenSecondsLeft => "ten-seconds-left",
        AudioTransitionCue.LastRound => "last-round",
        AudioTransitionCue.WorkoutComplete => "workout-complete",
        _ => throw Unmapped(cue),
    });

    /// <summary>Key of a feedback phrase.</summary>
    public static AudioFragmentKey ForFeedback(AudioFeedbackCue cue) => new(AudioFragmentCategory.Feedback, cue switch
    {
        AudioFeedbackCue.Good => "good",
        AudioFeedbackCue.KeepGoing => "keep-going",
        AudioFeedbackCue.StaySharp => "stay-sharp",
        AudioFeedbackCue.WellDone => "well-done",
        AudioFeedbackCue.SlowingDown => "slowing-down",
        AudioFeedbackCue.SpeedingUp => "speeding-up",
        _ => throw Unmapped(cue),
    });

    /// <summary>The whole spoken name of a middle round from 2 through one less than the product's maximum round count.</summary>
    public static AudioFragmentKey ForRoundNumber(int number)
    {
        if (number < 2 || number >= WorkoutDurationCaps.Default.MaxRounds)
        {
            throw new ArgumentOutOfRangeException(nameof(number), number, $"A numbered middle round must be between 2 and {WorkoutDurationCaps.Default.MaxRounds - 1}.");
        }

        return new AudioFragmentKey(AudioFragmentCategory.Transition, $"round-number-{number}");
    }

    /// <summary>Every numbered middle-round phrase needed by the product's default workout limits.</summary>
    public static IReadOnlyList<AudioFragmentKey> RoundNumberKeys() =>
        [.. Enumerable.Range(2, WorkoutDurationCaps.Default.MaxRounds - 2).Select(ForRoundNumber)];

    /// <summary>The two generic and all numbered phrases available for a middle round.</summary>
    public static IReadOnlyList<AudioFragmentKey> MiddleRoundKeys() => [MiddleRoundGo, MiddleRoundNext, .. RoundNumberKeys()];

    /// <summary>Selects a start, random middle, or always-final phrase family for a round.</summary>
    public static AudioFragmentKey ForRoundAnnouncement(int number, int total, GenerationRandom random)
    {
        ArgumentNullException.ThrowIfNull(random);
        if (total < 1 || total > WorkoutDurationCaps.Default.MaxRounds)
        {
            throw new ArgumentOutOfRangeException(nameof(total), total, $"The round count must be between 1 and {WorkoutDurationCaps.Default.MaxRounds}.");
        }

        if (number < 1 || number > total)
        {
            throw new ArgumentOutOfRangeException(nameof(number), number, "The round number must be within the workout.");
        }

        if (number == total)
        {
            return PureCoachLines.Key(CoachLine.LastRound);
        }

        if (number == 1)
        {
            return ForTransition(AudioTransitionCue.RoundStart);
        }

        AudioFragmentKey[] choices = [MiddleRoundGo, MiddleRoundNext, ForRoundNumber(number)];
        return choices[random.NextInt(choices.Length)];
    }

    /// <summary>
    /// Every non-technique key a complete voice pack must contain: all instructions, transitions, feedback phrases,
    /// announced durations and the wordings of the coach lines. Technique keys depend on the technique catalogue; get them from <see cref="ForTechnique"/>.
    /// </summary>
    public static IReadOnlyList<AudioFragmentKey> FixedKeys()
    {
        var keys = new List<AudioFragmentKey>();
        keys.AddRange(Enum.GetValues<AudioInstructionCue>().Select(ForInstruction));
        keys.AddRange(Enum.GetValues<AudioTransitionCue>().Select(ForTransition));
        keys.AddRange(Enum.GetValues<AudioFeedbackCue>().Select(ForFeedback));
        keys.AddRange(AnnouncedDurations.Select(d => new AudioFragmentKey(AudioFragmentCategory.Duration, d.Name)));
        keys.AddRange(MiddleRoundKeys());
        keys.AddRange(PureCoachLines.NewKeys());
        return keys;
    }

    /// <summary>
    /// The technique clips a complete voice pack needs in addition to the keys of the techniques that have no side: the bare
    /// (side-less) clips spoken when a technique is on the opposite side of the previous strike, the explicit left and right
    /// clips, and the punch numbers 1 to 6.
    /// See <see cref="PureSpokenTechniques"/>.
    /// </summary>
    public static IReadOnlyList<AudioFragmentKey> SpokenVariantKeys() =>
        [.. PureSpokenTechniques.BareKeys(), .. PureSpokenTechniques.SidedKeys(), .. PureSpokenTechniques.NumberKeys()];

    /// <summary>The distinct technique keys needed to speak all <paramref name="calls"/>, in first-seen order.</summary>
    public static IReadOnlyList<AudioFragmentKey> TechniqueKeys(IEnumerable<TechniqueCall> calls)
    {
        ArgumentNullException.ThrowIfNull(calls);
        return calls.Select(ForTechnique).Distinct().ToArray();
    }

    private static InvalidOperationException Unmapped<T>(T value) where T : struct, Enum =>
        new($"{typeof(T).Name} value '{value}' has no audio vocabulary key.");
}
