using Ccw.Boxing.BoxingTrainer.Domain.Audio;
using Ccw.Boxing.BoxingTrainer.Domain.Workouts;
using Ccw.Boxing.BoxingTrainer.Primitives.Features.Audio;

namespace Ccw.Boxing.BoxingTrainer.Primitives.Features.Execution;

/// <summary>What the coach says in a drill: an optional opening announcement and the repeating command units.</summary>
/// <param name="Intro">Opening announcement (techniques and, when a phrase exists, the drill length); empty when the drill starts with its first command. The exercise countdown starts only after it has been spoken.</param>
/// <param name="Units">Cues spoken in turn and then cyclically (one technique, or the whole combination); empty when the coach stays silent after the intro.</param>
/// <param name="UnitInterval">Planned start-to-start gap between consecutive units.</param>
public sealed record DrillCuePlan(IReadOnlyList<AudioFragmentKey> Intro, IReadOnlyList<IReadOnlyList<AudioFragmentKey>> Units, TimeSpan UnitInterval)
{
    /// <summary>The unit for the zero-based <paramref name="index"/>, wrapping around the list; null when there are no units.</summary>
    public IReadOnlyList<AudioFragmentKey>? UnitAt(int index) => Units.Count == 0 ? null : Units[index % Units.Count];
}

/// <summary>
/// Turns a <see cref="DrillPlan"/> into the audio it needs, using the semantic vocabulary only. Individual commands become
/// one unit per technique at the command interval; a continuous sequence is one unit repeated at the command interval;
/// coach-paced repetition is one unit repeated at the repeat interval; timed self-paced repetition and conditioning are an
/// announcement followed by silence. Deterministic, no timing or playback.
/// </summary>
public static class PureDrillCuePlan
{
    /// <summary>Builds the cue plan of <paramref name="drill"/>.</summary>
    public static DrillCuePlan Create(DrillPlan drill)
    {
        ArgumentNullException.ThrowIfNull(drill);
        var keys = drill.Techniques.Select(PureAudioVocabulary.ForTechnique).ToArray();
        return drill.ExecutionMode switch
        {
            DrillExecutionMode.IndividualCommands => new DrillCuePlan([], keys.Select(k => (IReadOnlyList<AudioFragmentKey>)[k]).ToArray(), drill.CommandInterval),
            DrillExecutionMode.ContinuousSequence => new DrillCuePlan([], [keys], drill.CommandInterval),
            DrillExecutionMode.CoachPacedRepetition => new DrillCuePlan([], [keys], drill.RepeatInterval ?? drill.CommandInterval),
            DrillExecutionMode.TimedSelfPacedRepetition or DrillExecutionMode.Conditioning => new DrillCuePlan(Announcement(keys, drill.Duration), [], TimeSpan.Zero),
            _ => throw new InvalidOperationException($"Drill execution mode '{drill.ExecutionMode}' has no cue plan."),
        };
    }

    private static IReadOnlyList<AudioFragmentKey> Announcement(AudioFragmentKey[] keys, TimeSpan duration) =>
        PureAudioVocabulary.TryForDuration(duration, out var durationKey) ? [.. keys, durationKey] : keys;
}
