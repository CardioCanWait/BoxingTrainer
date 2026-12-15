namespace Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Commands;

/// <summary>Stores the requested speed of spoken coach commands.</summary>
/// <param name="Percent">The requested speed in percent of the usual speed, normalized to the slider's supported range and steps.</param>
public sealed record SaveVoiceSpeedCommand(int Percent);
