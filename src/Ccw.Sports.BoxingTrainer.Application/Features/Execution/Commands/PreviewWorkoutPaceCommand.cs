namespace Ccw.Sports.BoxingTrainer.Application.Features.Execution.Commands;

/// <summary>Changes the live workout pace while a Settings slider is moving, without recording or checkpointing each intermediate value.</summary>
public sealed record PreviewWorkoutPaceCommand(int PacePercent);
