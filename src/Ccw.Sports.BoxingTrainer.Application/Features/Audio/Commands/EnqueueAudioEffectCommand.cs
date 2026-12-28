using Ccw.Sports.BoxingTrainer.Domain.Audio;

namespace Ccw.Sports.BoxingTrainer.Application.Features.Audio.Commands;

/// <summary>Queues an isolated nonverbal effect on the shared audio scheduler.</summary>
public sealed record EnqueueAudioEffectCommand(AudioEffectCue Effect, Func<bool>? StartCondition = null);
