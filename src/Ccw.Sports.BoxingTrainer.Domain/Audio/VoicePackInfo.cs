namespace Ccw.Sports.BoxingTrainer.Domain.Audio;

/// <summary>One voice the user can choose for the coach, as listed by <c>IAudioManifestPort</c>.</summary>
/// <param name="VoiceId">Stable identifier of the voice pack, the value that is stored when it is chosen.</param>
/// <param name="Speaker">The speaker's name, shown as it is in every language.</param>
/// <param name="Locale">BCP-47 language tag the voice speaks.</param>
public sealed record VoicePackInfo(string VoiceId, string Speaker, string Locale);
