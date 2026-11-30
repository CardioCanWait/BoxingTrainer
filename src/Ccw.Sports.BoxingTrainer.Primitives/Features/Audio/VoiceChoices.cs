using Ccw.Sports.BoxingTrainer.Domain.Audio;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;

/// <summary>The voices the user can choose from and the one the coach speaks with.</summary>
/// <param name="Voices">Every available voice.</param>
/// <param name="SelectedVoiceId">The id of the voice in use, always one of <paramref name="Voices"/>.</param>
public sealed record VoiceChoices(IReadOnlyList<VoicePackInfo> Voices, string SelectedVoiceId);
