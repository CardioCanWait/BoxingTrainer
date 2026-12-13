using Ccw.Sports.BoxingTrainer.Domain.Audio;
using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Execution;

/// <summary>What the coach says in a drill: an optional opening announcement and the repeating command units.</summary>
/// <param name="Intro">Opening announcement (techniques and, when a phrase exists, the drill length); empty when the drill starts with its first command. The exercise countdown starts only after it has been spoken.</param>
/// <param name="Units">Cues spoken in turn and then cyclically (one technique, or the whole combination); empty when the coach stays silent after the intro.</param>
/// <param name="UnitInterval">Planned start-to-start gap between consecutive units; unused for called combinations.</param>
/// <param name="FragmentGap">Silence between the spoken moves of a unit.</param>
public sealed record DrillCuePlan(IReadOnlyList<AudioFragmentKey> Intro, IReadOnlyList<IReadOnlyList<AudioFragmentKey>> Units, TimeSpan UnitInterval, TimeSpan FragmentGap = default)
{
    /// <summary>The unit for the zero-based <paramref name="index"/>, wrapping around the list; null when there are no units.</summary>
    public IReadOnlyList<AudioFragmentKey>? UnitAt(int index) => Units.Count == 0 ? null : Units[index % Units.Count];
}

/// <summary>
/// Turns a <see cref="DrillPlan"/> into the audio it needs, using the semantic vocabulary only. Individual commands become
/// one unit per technique at the command interval; a continuous sequence is one unit repeated at the command interval;
/// coach-paced repetition is one unit repeated at the repeat interval; timed self-paced repetition and conditioning are an
/// announcement followed by silence; a called combination is one unit spoken with a pause between moves. Which clip each technique speaks (bare, explicit left/right or a punch number) is decided
/// once per drill by <see cref="PureSpokenTechniques"/> over the whole technique list, so every restart of a repeated
/// combination begins with its explicit first technique. Deterministic, no timing or playback.
/// </summary>
public static class PureDrillCuePlan
{
    /// <summary>The maximum natural handover planned between spoken moves in a called combination.</summary>
    public static readonly TimeSpan MaxCalledCombinationFragmentGap = TimeSpan.FromMilliseconds(150);

    /// <summary>Builds the cue plan of <paramref name="drill"/>, voicing its techniques in the given <paramref name="style"/> for a user of the given <paramref name="stance"/>.</summary>
    /// <remarks>A saved drill whose technique ids are no longer in the catalog produces no cues.</remarks>
    public static DrillCuePlan Create(DrillPlan drill, TechniqueCueStyle style, FighterStance stance)
    {
        ArgumentNullException.ThrowIfNull(drill);
        var keys = PureSpokenTechniques.Resolve(drill.Techniques, style, stance, TechniqueCatalog.Default).ToArray();
        if (keys.Length == 0)
        {
            return new DrillCuePlan([], [], TimeSpan.Zero);
        }

        return drill.ExecutionMode switch
        {
            DrillExecutionMode.IndividualCommands => new DrillCuePlan([], keys.Select(k => (IReadOnlyList<AudioFragmentKey>)[k]).ToArray(), drill.CommandInterval),
            DrillExecutionMode.ContinuousSequence => new DrillCuePlan([], [keys], drill.CommandInterval),
            DrillExecutionMode.CoachPacedRepetition => new DrillCuePlan([], [keys], drill.RepeatInterval ?? drill.CommandInterval),
            DrillExecutionMode.TimedSelfPacedRepetition or DrillExecutionMode.Conditioning => new DrillCuePlan(Announcement(keys, drill.Duration), [], TimeSpan.Zero),
            DrillExecutionMode.CalledCombination => new DrillCuePlan([], [keys], TimeSpan.Zero, Min(drill.CommandInterval, MaxCalledCombinationFragmentGap)),
            _ => throw new InvalidOperationException($"Drill execution mode '{drill.ExecutionMode}' has no cue plan."),
        };
    }

    private static TimeSpan Min(TimeSpan first, TimeSpan second) => first < second ? first : second;

    private static IReadOnlyList<AudioFragmentKey> Announcement(AudioFragmentKey[] keys, TimeSpan duration) =>
        PureAudioVocabulary.TryForDuration(duration, out var durationKey) ? [.. keys, durationKey] : keys;
}
