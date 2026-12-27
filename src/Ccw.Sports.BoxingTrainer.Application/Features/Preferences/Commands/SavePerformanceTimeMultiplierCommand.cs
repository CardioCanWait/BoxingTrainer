namespace Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Commands;

/// <summary>Stores the multiplier applied to strike-based combination performance time.</summary>
/// <param name="Percent">The requested percentage, normalized to the supported range and steps.</param>
public sealed record SavePerformanceTimeMultiplierCommand(int Percent);
