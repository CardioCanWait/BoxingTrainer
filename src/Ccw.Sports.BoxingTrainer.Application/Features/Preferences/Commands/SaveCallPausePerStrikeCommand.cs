namespace Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Commands;

/// <summary>Stores the extra silence every further strike of a call adds.</summary>
/// <param name="Milliseconds">The requested pause, normalized to the slider's supported range and steps.</param>
public sealed record SaveCallPausePerStrikeCommand(int Milliseconds);
