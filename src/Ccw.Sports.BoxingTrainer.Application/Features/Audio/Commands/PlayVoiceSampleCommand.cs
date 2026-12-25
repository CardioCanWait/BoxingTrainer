namespace Ccw.Sports.BoxingTrainer.Application.Features.Audio.Commands;

/// <summary>Plays a short sample in the chosen voice and style. Handled by <c>VoiceSampleService</c>.</summary>
public sealed record PlayVoiceSampleCommand(int PacePercent = Primitives.Features.Execution.PurePaceLadder.NominalPercent);
