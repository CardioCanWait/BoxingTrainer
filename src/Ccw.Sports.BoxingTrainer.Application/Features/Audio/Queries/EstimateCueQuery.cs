using Ccw.Sports.BoxingTrainer.Domain.Audio;

namespace Ccw.Sports.BoxingTrainer.Application.Features.Audio.Queries;

/// <summary>
/// Asks the audio scheduler how long speaking the fragments takes on this device with the active voice pack: the recording lengths, the delay the player
/// typically adds to each recording, and the gaps between them. The answer is
/// null when the pack cannot speak all of them. The execution engine uses it to start a called combination only when it can still be finished.
/// </summary>
/// <param name="Fragments">Fragments of the cue, in order.</param>
/// <param name="FragmentGap">Silence to be heard between two fragments, the silent edges of the recordings included.</param>
/// <param name="SpeechSpeed">How much faster than recorded the fragments are spoken; 1 is as recorded.</param>
public sealed record EstimateCueQuery(IReadOnlyList<AudioFragmentKey> Fragments, TimeSpan FragmentGap = default, double SpeechSpeed = 1);
