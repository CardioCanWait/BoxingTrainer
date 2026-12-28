using Ccw.Sports.BoxingTrainer.Domain.Audio;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;

namespace Ccw.Sports.BoxingTrainer.Application.Features.Audio.Commands;

/// <summary>
/// Asks the audio scheduler to speak a cue: the given fragments played in order, back to back or with <see cref="FragmentGap"/> between them. <see cref="MaxStartDelay"/> is how
/// long the cue may wait behind other speech before it is no longer worth saying (a "Jab!" that would start two seconds
/// late is dropped); null means it always waits its turn.
/// </summary>
/// <param name="Fragments">Fragments to speak in order; at least one.</param>
/// <param name="Priority">Importance when several cues are waiting.</param>
/// <param name="MaxStartDelay">Longest acceptable wait before playback starts, or null for no limit.</param>
/// <param name="FragmentGap">Additional pause inserted between consecutive fragments, after each preceding fragment has finished; none by default.</param>
/// <param name="StartCondition">Asked when the cue gets its turn, right before the first fragment; when it answers false the cue is dropped. It may run inline on the caller's <c>Handle</c> stack when playback starts synchronously. It must be quick and must not call the scheduler.</param>
/// <param name="SpeechSpeed">How much faster than recorded the fragments are spoken, the pitch kept; 1 is as recorded.</param>
/// <param name="FragmentStarted">Told the zero-based position of each fragment right before it is played. It may run inline on the caller's <c>Handle</c> stack when playback starts synchronously. It must be quick and must not call the scheduler.</param>
/// <param name="PlayCombinationChangeEffect">Whether to play the bundled transition effect before speaking this cue.</param>
public sealed record EnqueueAudioCueCommand(IReadOnlyList<AudioFragmentKey> Fragments, AudioCuePriority Priority = AudioCuePriority.Normal, TimeSpan? MaxStartDelay = null, TimeSpan FragmentGap = default, Func<bool>? StartCondition = null, Action<int>? FragmentStarted = null, double SpeechSpeed = 1, bool PlayCombinationChangeEffect = false)
{
    /// <summary>Conservative duration used when checking whether a called combination can fit in a round.</summary>
    public static TimeSpan CombinationChangeEffectDuration => PureAudioEffect.Duration(AudioEffectCue.CombinationChange);
}
