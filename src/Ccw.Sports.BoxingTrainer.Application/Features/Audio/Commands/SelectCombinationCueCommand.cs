using Ccw.Sports.BoxingTrainer.Domain.Audio;

namespace Ccw.Sports.BoxingTrainer.Application.Features.Audio.Commands;

/// <summary>Chooses the sound played before a changed combination.</summary>
public sealed record SelectCombinationCueCommand(AudioEffectCue Effect);
