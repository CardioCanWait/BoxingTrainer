namespace Ccw.Sports.BoxingTrainer.Application.Features.Audio.Commands;

/// <summary>Chooses the coach voice. Handled by <c>VoiceSelectionService</c>.</summary>
public sealed record SelectVoiceCommand(string VoiceId);
