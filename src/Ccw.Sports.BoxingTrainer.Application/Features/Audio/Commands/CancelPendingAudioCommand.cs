namespace Ccw.Sports.BoxingTrainer.Application.Features.Audio.Commands;

/// <summary>
/// Discards every cue still waiting in the audio scheduler (for example when the user pauses or ends the workout). With
/// <paramref name="StopCurrent"/> the cue being spoken right now is stopped as well; otherwise it finishes.
/// </summary>
/// <param name="StopCurrent">True to also stop the cue that is currently playing.</param>
public sealed record CancelPendingAudioCommand(bool StopCurrent = false);
