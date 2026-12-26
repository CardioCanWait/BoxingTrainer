namespace Ccw.Sports.BoxingTrainer.Application.Features.Adaptation.Commands;

/// <summary>Sets the starting pace for the next workout while preserving other adaptation preferences.</summary>
public sealed record SetStartingPaceCommand(int PacePercent);
