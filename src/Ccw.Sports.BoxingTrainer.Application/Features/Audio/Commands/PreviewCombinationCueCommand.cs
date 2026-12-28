using Ccw.Sports.BoxingTrainer.Domain.Audio;

namespace Ccw.Sports.BoxingTrainer.Application.Features.Audio.Commands;

/// <summary>Plays one combination-change effect without selecting it.</summary>
public sealed record PreviewCombinationCueCommand(AudioEffectCue Effect);
