namespace Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Commands;

/// <summary>Stores the requested extra pause between spoken coach commands.</summary>
/// <param name="Milliseconds">The requested pause, normalized to the slider's supported range and steps.</param>
public sealed record SaveCommandSpacingCommand(int Milliseconds);
