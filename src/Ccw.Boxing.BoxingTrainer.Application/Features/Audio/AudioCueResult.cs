using Ccw.Boxing.BoxingTrainer.Domain.Audio;

namespace Ccw.Boxing.BoxingTrainer.Application.Features.Audio;

/// <summary>How a cue given to the audio scheduler ended.</summary>
public enum AudioCueOutcome
{
    /// <summary>Every fragment was spoken.</summary>
    Played = 1,

    /// <summary>The cue waited longer than its maximum start delay and was skipped.</summary>
    Dropped = 2,

    /// <summary>The cue was removed from the queue or stopped while playing.</summary>
    Cancelled = 3,

    /// <summary>The active voice pack lacks one or more fragments, so nothing was played.</summary>
    Unspeakable = 4,

    /// <summary>The player failed while speaking the cue; the scheduler carried on with the next cue.</summary>
    Failed = 5,
}

/// <summary>Final state of one cue: the outcome, the fragments the voice pack lacked (for <see cref="AudioCueOutcome.Unspeakable"/>) and a failure description (for <see cref="AudioCueOutcome.Failed"/>).</summary>
/// <param name="Outcome">How the cue ended.</param>
/// <param name="MissingFragments">Fragments absent from the voice pack; empty otherwise.</param>
/// <param name="FailureMessage">Message of the player failure; null otherwise.</param>
public sealed record AudioCueResult(AudioCueOutcome Outcome, IReadOnlyList<AudioFragmentKey> MissingFragments, string? FailureMessage = null)
{
    /// <summary>Creates a result with no missing fragments and no failure.</summary>
    public static AudioCueResult Of(AudioCueOutcome outcome) => new(outcome, []);
}
