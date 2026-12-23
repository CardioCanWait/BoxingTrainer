namespace Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Commands;

/// <summary>Stores the silence after a call of one strike.</summary>
/// <param name="Milliseconds">The requested pause, normalized to the slider's supported range and steps.</param>
public sealed record SaveCallPauseBaseCommand(int Milliseconds);
